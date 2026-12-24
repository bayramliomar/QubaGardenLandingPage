using QubaGarden.Domain.Common;

namespace QubaGarden.Domain.Admin;

/// <summary>Panelin yeganə hesabı. Açıq mətnli sirr saxlamır — yalnız hash və ya şifrələnmiş dəyər.</summary>
public sealed class AdminAccount
{
    public const int MaxFailedAttempts = 5;

    public static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(15);

    public static readonly TimeSpan SetupLifetime = TimeSpan.FromMinutes(30);

    private AdminAccount()
    {
    }

    public Guid Id { get; private set; }

    /// <summary><c>null</c> — giriş bağlıdır.</summary>
    public string? PasswordHash { get; private set; }

    public string? ProtectedTotpSecret { get; private set; }

    /// <summary>Son qəbul edilmiş kodun addımı: eyni kod ikinci dəfə işləmir.</summary>
    public long LastTotpStep { get; private set; }

    public List<string> RecoveryCodeHashes { get; private set; } = [];

    public int FailedAttempts { get; private set; }

    public DateTimeOffset? LockedUntil { get; private set; }

    public string? SetupTokenHash { get; private set; }

    public DateTimeOffset? SetupExpiresAt { get; private set; }

    /// <summary>Quraşdırma bitənə qədər gözləyən Authenticator açarı.</summary>
    public string? PendingTotpSecret { get; private set; }

    public static AdminAccount Create(DateTimeOffset now) => new() { Id = Guid.CreateVersion7(now) };

    public bool IsLocked(DateTimeOffset now) => LockedUntil > now;

    public bool CanSetUp(string tokenHash, DateTimeOffset now) =>
        SetupTokenHash is not null && SetupTokenHash == tokenHash && SetupExpiresAt > now;

    /// <summary>Birdəfəlik quraşdırma linki verir. Mövcud giriş quraşdırma bitənə qədər işləyir.</summary>
    public void StartSetup(string tokenHash, string protectedTotpSecret, DateTimeOffset now)
    {
        SetupTokenHash = tokenHash;
        SetupExpiresAt = now + SetupLifetime;
        PendingTotpSecret = protectedTotpSecret;
    }

    public void CompleteSetup(string passwordHash, long totpStep, IEnumerable<string> recoveryCodeHashes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        ProtectedTotpSecret = PendingTotpSecret ?? throw new DomainException("Quraşdırma başlanmayıb.");
        PasswordHash = passwordHash;
        RecoveryCodeHashes = [.. recoveryCodeHashes];
        ClearSetup();
        RegisterSuccess(totpStep);
    }

    public void RegisterFailure(DateTimeOffset now)
    {
        FailedAttempts++;

        if (FailedAttempts >= MaxFailedAttempts)
        {
            LockedUntil = now + LockDuration;
            FailedAttempts = 0;
        }
    }

    public void RegisterSuccess(long totpStep)
    {
        LastTotpStep = totpStep;
        FailedAttempts = 0;
        LockedUntil = null;
    }

    /// <summary>Ehtiyat kodu xərcləyir. Kod birdəfəlikdir.</summary>
    public bool UseRecoveryCode(string codeHash)
    {
        if (!RecoveryCodeHashes.Contains(codeHash))
        {
            return false;
        }

        RecoveryCodeHashes = [.. RecoveryCodeHashes.Where(hash => hash != codeHash)];
        return true;
    }

    /// <summary>Girişi tam bağlayır; yenidən yalnız yeni quraşdırma linki ilə açılır.</summary>
    public void Disable()
    {
        PasswordHash = null;
        ProtectedTotpSecret = null;
        RecoveryCodeHashes = [];
        ClearSetup();
    }

    private void ClearSetup()
    {
        SetupTokenHash = null;
        SetupExpiresAt = null;
        PendingTotpSecret = null;
    }
}
