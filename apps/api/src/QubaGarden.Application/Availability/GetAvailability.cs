using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Availability;

/// <summary>
/// Saytın təqvimi üçün doluluq sorğusu.
/// </summary>
/// <remarks>
/// <para>
/// Hesablamanın özü <see cref="OccupancyCalculator"/>-dadır; bu sinif yalnız
/// blokları yükləyir və nəticəni yığır (ADR-0003 — MediatR yoxdur, adi siniflər).
/// </para>
/// <para>
/// Bir bölmənin doluluğu valideyn və övlad bloklarından da asılı olduğuna görə
/// <b>bütün üç bölmə bir sorğuda</b> yüklənir — hər bölmə üçün ayrıca DB sorğusu
/// eyni sətirləri təkrar oxuyardı.
/// </para>
/// <para>
/// Platformada bağlı, amma rezervasiyası bizə məlum olmayan günlər də dolu sayılır (ADR-0013).
/// İxrac bu sinifdən istifadə etmir.
/// </para>
/// </remarks>
public sealed class GetAvailability(IBlockReader blocks, IPlatformClosureReader closures, TimeProvider timeProvider)
{
    private readonly IBlockReader _blocks = blocks ?? throw new ArgumentNullException(nameof(blocks));

    /// <summary>Bir bölmənin doluluğu.</summary>
    public async Task<UnitAvailability> ForUnitAsync(
        UnitId unit,
        DateRange window,
        CancellationToken cancellationToken = default)
    {
        var sources = UnitHierarchy.OccupancySources(unit);
        var loaded = await _blocks.GetBlocksAsync(sources, window, cancellationToken).ConfigureAwait(false);

        var closed = await closures.GetAsync(window, cancellationToken).ConfigureAwait(false);

        return new UnitAvailability(unit, window, Occupied(unit, Published(loaded), closed));
    }

    /// <summary>Hər üç bölmənin doluluğu — bir DB sorğusu ilə.</summary>
    public async Task<IReadOnlyList<UnitAvailability>> ForAllUnitsAsync(
        DateRange window,
        CancellationToken cancellationToken = default)
    {
        var loaded = await _blocks
            .GetBlocksAsync(UnitHierarchy.All, window, cancellationToken)
            .ConfigureAwait(false);

        var published = Published(loaded);
        var closed = await closures.GetAsync(window, cancellationToken).ConfigureAwait(false);

        return [.. UnitHierarchy.All.Select(unit =>
            new UnitAvailability(unit, window, Occupied(unit, published, closed)))];
    }

    private static IReadOnlyList<DateRange> Occupied(
        UnitId unit, IEnumerable<CalendarBlock> published, IEnumerable<ClosedByPlatform> closed) =>
        DateRanges.Normalize(
        [
            .. OccupancyCalculator.EffectiveOccupancy(unit, published),
            .. Closures.Closing(unit, closed).Select(closure => closure.Range),
        ]);

    private List<CalendarBlock> Published(IReadOnlyList<CalendarBlock> loaded)
    {
        var now = timeProvider.GetUtcNow();
        return [.. loaded.Where(block => block.IsPublished(now))];
    }
}
