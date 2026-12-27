namespace QubaGarden.Application.Partnership;

/// <summary>Son 24 saatın məktub sayı. Yaddaşdadır: proqram yenidən başlayanda sıfırlanır, bazaya heç nə yazılmır.</summary>
public sealed class OfferLimits(TimeProvider timeProvider)
{
    /// <summary>Bir internet ünvanından.</summary>
    public const int PerVisitor = 5;

    /// <summary>Ünvanı saxtalaşdırmaq olar, ona görə ümumi hədd də var.</summary>
    public const int PerDay = 50;

    private readonly Lock _lock = new();
    private readonly List<(string? Address, DateTimeOffset At)> _sent = [];

    /// <summary>Göndərməzdən əvvəl çağırılır ki, eyni anda gələn sorğular da həddə düşsün.</summary>
    public bool TryTake(string? address)
    {
        var now = timeProvider.GetUtcNow();

        lock (_lock)
        {
            _sent.RemoveAll(item => item.At <= now - TimeSpan.FromDays(1));

            if (_sent.Count >= PerDay || _sent.Count(item => item.Address == address) >= PerVisitor)
            {
                return false;
            }

            _sent.Add((address, now));
            return true;
        }
    }
}
