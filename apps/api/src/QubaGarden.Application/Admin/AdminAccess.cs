using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Admin;
using QubaGarden.Domain.Audit;

namespace QubaGarden.Application.Admin;

public enum SignInStatus
{
    Success,
    Invalid,
    Locked,

    /// <summary>Bu ünvan artıq paneli aça bilmir.</summary>
    Blocked,
}

/// <param name="AttemptsLeft">Ünvan bloklanana qədər qalan cəhdlər; səhv sayılmayıbsa <c>null</c>.</param>
public sealed record SignInResult(SignInStatus Status, string? Token = null, int? AttemptsLeft = null);

/// <summary>Girişlər: açmaq, yoxlamaq, bağlamaq.</summary>
public sealed class AdminAccess(
    IAdminStore store,
    IPasswordHasher passwords,
    ITotp totp,
    ISecretTokens tokens,
    AddressGuard addresses,
    TimeProvider timeProvider)
{
    public const string Actor = "admin";

    /// <remarks>Şifrənin, yoxsa kodun səhv olduğu <b>bildirilmir</b>.</remarks>
    public async Task<SignInResult> SignInAsync(
        string password, string code, string client, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(password);
        ArgumentNullException.ThrowIfNull(code);

        var now = timeProvider.GetUtcNow();
        var account = await store.GetAccountAsync(cancellationToken).ConfigureAwait(false);

        if (account?.PasswordHash is not { } hash || account.ProtectedTotpSecret is not { } secret)
        {
            return new SignInResult(SignInStatus.Invalid);
        }

        if (account.IsLocked(now))
        {
            return new SignInResult(SignInStatus.Locked);
        }

        if (!passwords.Verify(password, hash) || !AcceptCode(account, secret, code, now))
        {
            account.RegisterFailure(now);
            var locked = account.IsLocked(now);
            var failure = Audit(locked ? AddressGuard.SignInLocked : AddressGuard.SignInFailed, client, now);

            if (!await store.SaveAsync(failure, cancellationToken).ConfigureAwait(false))
            {
                return new SignInResult(SignInStatus.Invalid);
            }

            var left = await addresses.CountFailureAsync(client, cancellationToken).ConfigureAwait(false);
            return left == 0
                ? new SignInResult(SignInStatus.Blocked)
                : new SignInResult(locked ? SignInStatus.Locked : SignInStatus.Invalid, AttemptsLeft: left);
        }

        var token = tokens.CreateToken();
        store.Add(AdminSession.Create(tokens.Hash(token), now));

        return await store.SaveAsync(Audit(AddressGuard.SignedIn, client, now), cancellationToken).ConfigureAwait(false)
            ? new SignInResult(SignInStatus.Success, token)
            : new SignInResult(SignInStatus.Invalid);
    }

    public async Task<bool> IsActiveAsync(string token, CancellationToken cancellationToken = default)
    {
        var session = await store.FindSessionAsync(tokens.Hash(token), cancellationToken).ConfigureAwait(false);
        var now = timeProvider.GetUtcNow();

        if (session is null || !session.IsActive(now))
        {
            return false;
        }

        if (session.Touch(now))
        {
            // Paralel sorğu artıq yazıbsa, nəticə eynidir.
            await store.SaveAsync(audit: null, cancellationToken).ConfigureAwait(false);
        }

        return true;
    }

    public async Task SignOutAsync(string token, bool everywhere, CancellationToken cancellationToken = default)
    {
        if (everywhere)
        {
            await store.RemoveAllSessionsAsync(cancellationToken).ConfigureAwait(false);
        }
        else if (await store.FindSessionAsync(tokens.Hash(token), cancellationToken).ConfigureAwait(false) is { } session)
        {
            store.Remove(session);
        }

        var action = everywhere ? "admin.signed_out_everywhere" : "admin.signed_out";
        await store.SaveAsync(Audit(action, string.Empty, timeProvider.GetUtcNow()), cancellationToken).ConfigureAwait(false);
    }

    private bool AcceptCode(AdminAccount account, string secret, string code, DateTimeOffset now)
    {
        if (totp.Verify(secret, code, account.LastTotpStep, now) is { } step)
        {
            account.RegisterSuccess(step);
            return true;
        }

        if (!account.UseRecoveryCode(tokens.Hash(NormalizeRecoveryCode(code))))
        {
            return false;
        }

        account.RegisterSuccess(account.LastTotpStep);
        return true;
    }

    internal static string NormalizeRecoveryCode(string code) =>
        code.Replace("-", string.Empty, StringComparison.Ordinal)
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .ToUpperInvariant();

    private static AuditEntry Audit(string action, string details, DateTimeOffset now) =>
        AuditEntry.Record(action, Actor, details, now);
}
