namespace QubaGarden.Domain.Visits;

/// <summary>Sahibkarın panelə girdiyi internet ünvanı. Bu ünvandan sayta girişlər statistikada sayılmır.</summary>
public sealed class OwnerAddress
{
    /// <summary>Ünvan sonra başqa adama, o cümlədən qonağa keçə bilər: yalnız bu qədər əvvəlki və sonrakı girişlər sahibkarındır.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromDays(7);

    private OwnerAddress()
    {
    }

    public string Address { get; private set; } = string.Empty;

    /// <summary>Paneldə sonuncu dəfə nə vaxt görünüb.</summary>
    public DateTimeOffset SeenAt { get; private set; }

    public static OwnerAddress See(string address, DateTimeOffset now) => new() { Address = address, SeenAt = now };
}
