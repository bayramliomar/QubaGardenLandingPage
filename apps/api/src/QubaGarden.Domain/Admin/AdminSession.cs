namespace QubaGarden.Domain.Admin;

/// <summary>
/// Bir cihazdakı giriş. Serverdə saxlanılır ki, istənilən an ləğv edilə bilsin.
/// </summary>
/// <remarks>Tokenin necə daşındığını bilmir: paneldə cookie, gələcək admin tətbiqində başlıq.</remarks>
public sealed class AdminSession
{
    public static readonly TimeSpan IdleLifetime = TimeSpan.FromHours(8);

    public static readonly TimeSpan MaxLifetime = TimeSpan.FromHours(24);

    private static readonly TimeSpan TouchInterval = TimeSpan.FromMinutes(5);

    private AdminSession() => TokenHash = string.Empty;

    public Guid Id { get; private set; }

    public string TokenHash { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset LastSeenAt { get; private set; }

    public static AdminSession Create(string tokenHash, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);

        return new AdminSession { Id = Guid.CreateVersion7(now), TokenHash = tokenHash, CreatedAt = now, LastSeenAt = now };
    }

    public bool IsActive(DateTimeOffset now) =>
        now < LastSeenAt + IdleLifetime && now < CreatedAt + MaxLifetime;

    /// <summary>İstifadəni qeyd edir. Yazmağa dəyməyəcək qədər tezdirsə <c>false</c>.</summary>
    public bool Touch(DateTimeOffset now)
    {
        if (now - LastSeenAt < TouchInterval)
        {
            return false;
        }

        LastSeenAt = now;
        return true;
    }
}
