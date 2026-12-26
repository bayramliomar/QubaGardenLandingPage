using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Import;

/// <summary>Bir elanın bir çəkilişinin nəticəsi.</summary>
/// <param name="Channel">Platforma.</param>
/// <param name="Unit">Bölmə.</param>
/// <param name="Plan">Hesablanmış plan; çəkiliş uğursuz olubsa <c>null</c>.</param>
/// <param name="Error">Xəta mətni; uğurlu olubsa <c>null</c>.</param>
/// <param name="EventsRead">Feed-dən oxunmuş rezervasiya sayı.</param>
public sealed record ImportOutcome(
    Channel Channel,
    UnitId Unit,
    ReconciliationPlan? Plan,
    string? Error,
    int EventsRead)
{
    /// <summary>Platformanın bağlı göstərdiyi, rezervasiyası məlum olmayan günlər.</summary>
    public IReadOnlyList<DateRange> Closures { get; init; } = [];

    /// <summary>Bazaya yazılmış yeni blok sayı.</summary>
    public int Added { get; init; }

    /// <summary>Bazadan silinmiş blok sayı.</summary>
    public int Removed { get; init; }

    /// <summary>Feed-də görünməyən, amma ləğvi hələ təsdiqlənməmiş blok sayı.</summary>
    public int PendingRemovals { get; init; }

    /// <summary>Silmələr həddən çox olduğuna görə dayandırılıb.</summary>
    public bool RemovalsHalted { get; init; }

    /// <summary>Çəkiliş və parse uğurlu olubmu.</summary>
    public bool Succeeded => Error is null;

    public static ImportOutcome Success(ChannelListing listing, ReconciliationPlan plan, int eventsRead)
    {
        ArgumentNullException.ThrowIfNull(listing);
        return new ImportOutcome(listing.Channel, listing.Unit, plan, Error: null, eventsRead);
    }

    public static ImportOutcome Failure(ChannelListing listing, string error)
    {
        ArgumentNullException.ThrowIfNull(listing);
        ArgumentException.ThrowIfNullOrWhiteSpace(error);

        // Plan qəsdən null-dur: uğursuz çəkiliş heç bir silmə üçün əsas vermir.
        return new ImportOutcome(listing.Channel, listing.Unit, Plan: null, error, EventsRead: 0);
    }
}
