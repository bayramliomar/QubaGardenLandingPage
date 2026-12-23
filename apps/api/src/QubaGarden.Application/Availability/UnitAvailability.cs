using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Availability;

/// <summary>Bir bölmənin bir pəncərədəki doluluğu.</summary>
/// <param name="Unit">Bölmə.</param>
/// <param name="Window">Hesablamanın aparıldığı aralıq.</param>
/// <param name="OccupiedRanges">Dolu aralıqlar — normal formada, sıralanmış.</param>
public sealed record UnitAvailability(
    UnitId Unit,
    DateRange Window,
    IReadOnlyList<DateRange> OccupiedRanges);
