using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Units;

namespace QubaGarden.Domain.Calendar;

/// <summary>
/// Bir elanın feed-i ilə bazadakı blokları uyğunlaşdırmaq üçün plan.
/// </summary>
/// <param name="Unit">Hansı bölmə.</param>
/// <param name="Channel">Hansı platforma.</param>
/// <param name="ToAdd">Feed-də olan, bazada olmayan hadisələr.</param>
/// <param name="ToRemove">Bazada olan, feed-də artıq olmayan bloklar.</param>
/// <param name="Unchanged">Hər iki tərəfdə eyni qalan bloklar.</param>
/// <remarks>
/// <b>Plan özü heç nə dəyişmir.</b> Shadow rejimdə yalnız log-lanır; yazmaq
/// ayrıca addımdır və yalnız uğurlu çəkilişdən sonra icazəlidir.
/// </remarks>
public sealed record ReconciliationPlan(
    UnitId Unit,
    Channel Channel,
    IReadOnlyList<ImportedEvent> ToAdd,
    IReadOnlyList<CalendarBlock> ToRemove,
    IReadOnlyList<CalendarBlock> Unchanged)
{
    /// <summary>Tətbiq ediləsi dəyişiklik varmı.</summary>
    public bool HasChanges => ToAdd.Count > 0 || ToRemove.Count > 0;

    /// <summary>Boş plan — dəyişiklik yoxdur.</summary>
    public static ReconciliationPlan Empty(UnitId unit, Channel channel) =>
        new(unit, channel, [], [], []);
}
