using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Domain.Channels;

/// <summary>
/// Bir platformadakı bir elan — məsələn Airbnb-dəki "1-ci mərtəbə".
/// </summary>
/// <remarks>
/// <b>Sirr daşıyır.</b> <see cref="ExportTokenHash"/> heç vaxt API cavabında, log-da və ya
/// client kodunda görünməməlidir (SECURITY.md §1). Platformanın feed ünvanı burada
/// <b>saxlanılmır</b> — o, konfiqurasiyadadır, ona görə DB nüsxəsi ilə sızmır.
/// </remarks>
public sealed class ChannelListing
{
    private ChannelListing(
        Guid id,
        Channel channel,
        UnitId unit,
        string externalId,
        DateTimeOffset createdAt)
    {
        Id = id;
        Channel = channel;
        Unit = unit;
        ExternalId = externalId;
        CreatedAt = createdAt;
        IsActive = true;
    }

    /// <summary>EF Core üçün.</summary>
    private ChannelListing()
    {
        ExternalId = string.Empty;
    }

    public Guid Id { get; private set; }

    public Channel Channel { get; private set; }

    public UnitId Unit { get; private set; }

    /// <summary>Platformadakı elan ID-si, məsələn Airbnb <c>1721700918778425393</c>.</summary>
    public string ExternalId { get; private set; }

    /// <summary>Bizim feed-imizə giriş tokeninin hash-i — <b>açıq mətn saxlanılmır</b>.</summary>
    public string? ExportTokenHash { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset? LastSyncedAt { get; private set; }

    public string? LastError { get; private set; }

    /// <summary>Ardıcıl uğursuz çəkiliş sayı. 3-ə çatdıqda admin panelə xəbərdarlıq.</summary>
    public int ConsecutiveFailures { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static ChannelListing Create(
        Channel channel,
        UnitId unit,
        string externalId,
        DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(externalId);

        if (!Enum.IsDefined(channel))
        {
            throw new DomainException($"Naməlum kanal: {(int)channel}");
        }

        if (!Enum.IsDefined(unit))
        {
            throw new DomainException($"Naməlum bölmə: {(int)unit}");
        }

        return new ChannelListing(Guid.CreateVersion7(createdAt), channel, unit, externalId, createdAt);
    }

    /// <summary>Uğurlu sinxronizasiyadan sonra. Xəta sayğacını sıfırlayır.</summary>
    public void MarkSyncSucceeded(DateTimeOffset at)
    {
        LastSyncedAt = at;
        LastError = null;
        ConsecutiveFailures = 0;
    }

    /// <summary>
    /// Uğursuz çəkilişdən sonra. <b>Blok silmir</b> — şəbəkə xətası ləğv demək deyil.
    /// </summary>
    public void MarkSyncFailed(string error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        LastError = error;
        ConsecutiveFailures++;
    }

    /// <summary>
    /// İxrac tokeninin hash-ini təyin edir. Mövcud token əvəz olunmur — platformadakı link qırılardı.
    /// </summary>
    public void AssignExportToken(string tokenHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);

        if (ExportTokenHash is not null)
        {
            throw new DomainException($"{Channel} / {Unit} üçün link artıq yaradılıb.");
        }

        ExportTokenHash = tokenHash;
    }

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;
}
