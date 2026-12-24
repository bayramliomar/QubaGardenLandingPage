using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Admin;
using QubaGarden.Domain.Audit;

namespace QubaGarden.Application.Admin;

/// <summary>Şifrə və Authenticator-un qurulması. Yalnız serverdə yaradılan birdəfəlik linklə işləyir.</summary>
public sealed class AdminSetup(
    IAdminStore store,
    IPasswordHasher passwords,
    ITotp totp,
    ISecretTokens tokens,
    TimeProvider timeProvider)
{
    private const int RecoveryCodeCount = 8;

    /// <summary>Birdəfəlik token yaradır. Yalnız server əmrindən çağırılır — HTTP ünvanı yoxdur.</summary>
    public async Task<string> CreateLinkTokenAsync(CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var account = await store.GetAccountAsync(cancellationToken).ConfigureAwait(false);

        if (account is null)
        {
            account = AdminAccount.Create(now);
            store.Add(account);
        }

        var token = tokens.CreateToken();
        account.StartSetup(tokens.Hash(token), totp.CreateProtectedSecret(), now);

        return await SaveAsync("admin.setup_link_created", "system", now, cancellationToken).ConfigureAwait(false)
            ? token
            : throw new InvalidOperationException("Hesab bu anda dəyişir. Yenidən cəhd edin.");
    }

    /// <summary>Authenticator açarı; link etibarsızdırsa <c>null</c>.</summary>
    public async Task<string?> GetTotpSecretAsync(string token, CancellationToken cancellationToken = default)
    {
        var account = await FindAsync(token, cancellationToken).ConfigureAwait(false);
        return account?.PendingTotpSecret is { } secret ? totp.Reveal(secret) : null;
    }

    /// <summary>Quraşdırmanı bitirir və ehtiyat kodları <b>bir dəfə</b> qaytarır; link və ya kod səhvdirsə <c>null</c>.</summary>
    public async Task<IReadOnlyList<string>?> CompleteAsync(
        string token, string password, string code, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var account = await FindAsync(token, cancellationToken).ConfigureAwait(false);

        if (account?.PendingTotpSecret is not { } secret || totp.Verify(secret, code, lastStep: 0, now) is not { } step)
        {
            return null;
        }

        var recoveryCodes = Enumerable.Range(0, RecoveryCodeCount).Select(_ => tokens.CreateRecoveryCode()).ToList();
        account.CompleteSetup(
            passwords.Hash(password),
            step,
            recoveryCodes.Select(recovery => tokens.Hash(AdminAccess.NormalizeRecoveryCode(recovery))));

        // Köhnə şifrə ilə açılmış girişlər yeni şifrədən sonra yaşamamalıdır.
        await store.RemoveAllSessionsAsync(cancellationToken).ConfigureAwait(false);

        return await SaveAsync("admin.setup_completed", AdminAccess.Actor, now, cancellationToken).ConfigureAwait(false)
            ? recoveryCodes
            : null;
    }

    /// <summary>Təcili hal: bütün cihazları çıxarır və girişi bağlayır.</summary>
    public async Task LockAsync(CancellationToken cancellationToken = default)
    {
        var account = await store.GetAccountAsync(cancellationToken).ConfigureAwait(false);
        account?.Disable();
        await store.RemoveAllSessionsAsync(cancellationToken).ConfigureAwait(false);

        if (!await SaveAsync("admin.locked", "system", timeProvider.GetUtcNow(), cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException("Giriş BAĞLANMADI — hesab bu anda dəyişir. Yenidən cəhd edin.");
        }
    }

    private async Task<AdminAccount?> FindAsync(string token, CancellationToken cancellationToken)
    {
        var account = await store.GetAccountAsync(cancellationToken).ConfigureAwait(false);
        return account?.CanSetUp(tokens.Hash(token), timeProvider.GetUtcNow()) == true ? account : null;
    }

    private Task<bool> SaveAsync(string action, string actor, DateTimeOffset now, CancellationToken cancellationToken) =>
        store.SaveAsync(AuditEntry.Record(action, actor, string.Empty, now), cancellationToken);
}
