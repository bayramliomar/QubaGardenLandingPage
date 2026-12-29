using System.Net;
using System.Net.Sockets;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Audit;

namespace QubaGarden.Application.Admin;

/// <summary>Paneli aça bilməyən ünvan.</summary>
public sealed record BlockedAddress(string Address, DateTimeOffset Since);

/// <summary>
/// 3 səhv girişdən sonra ünvana paneli həmişəlik bağlayır. Yalnız serverdən və sahibkarın botundan açılır.
/// </summary>
/// <remarks>Vəziyyət tarixçədən oxunur: tarixçə silinə bilmədiyi üçün blok da izsiz itə bilməz.</remarks>
public sealed class AddressGuard(IAddressLog log, TimeProvider timeProvider)
{
    public const int MaxFailures = 3;

    /// <summary>Bundan köhnə səhvlər sayılmır: ayda bir dəfə səhv yazan sahibkar bloklanmamalıdır.</summary>
    public static readonly TimeSpan FailureWindow = TimeSpan.FromHours(24);

    internal const string SignedIn = "admin.signed_in";
    internal const string SignInFailed = "admin.sign_in_failed";
    internal const string SignInLocked = "admin.sign_in_locked";
    internal const string Blocked = "admin.address_blocked";
    internal const string Unblocked = "admin.address_unblocked";

    private const string UnblockCommand = "/unblock";
    private const string Prefix = "IP ";

    private static readonly string[] BlockActions = [Blocked, Unblocked];
    private static readonly string[] AttemptActions = [SignedIn, SignInFailed, SignInLocked, Unblocked];

    /// <summary>Ünvanın tarixçədəki yazılışı.</summary>
    public static string Describe(string address) => Prefix + address;

    public async Task<bool> IsBlockedAsync(string client, CancellationToken cancellationToken = default)
    {
        var history = await log.GetAsync(client, BlockActions, DateTimeOffset.MinValue, cancellationToken).ConfigureAwait(false);
        return history is [.., { Action: Blocked }];
    }

    /// <summary>Bloklu ünvanlar, ən yenisi əvvəldə.</summary>
    public async Task<IReadOnlyList<BlockedAddress>> GetBlockedAsync(CancellationToken cancellationToken = default)
    {
        var history = await log.GetAsync(client: null, BlockActions, DateTimeOffset.MinValue, cancellationToken).ConfigureAwait(false);

        return [.. history
            .GroupBy(entry => entry.Details, StringComparer.Ordinal)
            .Select(entries => entries.Last())
            .Where(last => last.Action == Blocked)
            .OrderByDescending(last => last.OccurredAt)
            .Select(last => new BlockedAddress(AddressOf(last.Details), last.OccurredAt))];
    }

    /// <summary>Yazılmış səhvdən sonra çağırılır. Qalan cəhdləri qaytarır; 0 — ünvan bloklandı.</summary>
    internal async Task<int> CountFailureAsync(string client, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var history = await log.GetAsync(client, AttemptActions, now - FailureWindow, cancellationToken).ConfigureAwait(false);
        var failures = history.Reverse().TakeWhile(entry => entry.Action is SignInFailed or SignInLocked).Count();

        if (failures < MaxFailures)
        {
            return MaxFailures - failures;
        }

        await log.AddAsync(AuditEntry.Record(Blocked, "system", client, now), cancellationToken).ConfigureAwait(false);
        return 0;
    }

    /// <summary><c>false</c> — ünvan bloklanmayıb.</summary>
    /// <param name="actor">Kim açdı: <c>server</c> və ya <c>telegram</c>.</param>
    public async Task<bool> UnblockAsync(IPAddress address, string actor, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(address);
        var client = Describe(address.ToString());

        if (!await IsBlockedAsync(client, cancellationToken).ConfigureAwait(false))
        {
            return false;
        }

        await log.AddAsync(AuditEntry.Record(Unblocked, actor, client, timeProvider.GetUtcNow()), cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    /// Botdakı düymənin əmri: <c>/unblock_203_0_113_5</c>. Əl ilə yazılanda da işləyir.
    /// </summary>
    public static string CommandFor(string address) =>
        IPAddress.TryParse(address, out var ip) && ip.AddressFamily == AddressFamily.InterNetwork
            ? $"{UnblockCommand}_{address.Replace('.', '_')}"
            : $"{UnblockCommand} {address}";

    public static ActionButton ButtonFor(string address) => new($"Aç: {address}", CommandFor(address));

    public static bool IsUnblockCommand(string text) => text?.StartsWith(UnblockCommand, StringComparison.Ordinal) == true;

    /// <summary>Əmrdəki ünvan; oxunmursa <c>null</c>.</summary>
    public static IPAddress? ParseCommand(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var address = text[UnblockCommand.Length..].Trim(' ', '_').Replace('_', '.');

        // Yarımçıq "1.2" də ünvan sayılır, ona görə yazılış eyni qalmalıdır.
        return IPAddress.TryParse(address, out var ip) && ip.ToString() == address ? ip : null;
    }

    internal static string AddressOf(string client) =>
        client.StartsWith(Prefix, StringComparison.Ordinal) ? client[Prefix.Length..] : client;
}
