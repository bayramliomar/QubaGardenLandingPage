using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Domain.Calendar;

/// <summary>
/// Bir bölmənin hansı günlərdə satıla bilmədiyini hesablayır.
/// </summary>
/// <remarks>
/// <para>
/// Saf funksiyalardır — I/O yoxdur, vaxtdan asılı deyil, tam test olunur.
/// Blokları haradan gəldiyi bu sinfi maraqlandırmır; onları yükləmək
/// <c>Application</c> qatının işidir.
/// </para>
/// <para>
/// Tərkib qaydası: <c>WholeHouse ⊃ { Floor1, Floor2 }</c>.
/// </para>
/// <code>
/// EffectiveOccupancy(unit) =
///       OwnBlocks(unit)
///     ∪ OwnBlocks(Ancestors(unit))
///     ∪ OwnBlocks(Descendants(unit))
/// </code>
/// <para>
/// <b>Qardaşlar bu düsturda yoxdur</b> — Floor2 tutulması Floor1-i bağlamır.
/// </para>
/// </remarks>
public static class OccupancyCalculator
{
    /// <summary>
    /// Bölmənin dolu olduğu aralıqlar — normal formada (sıralanmış, birləşdirilmiş).
    /// </summary>
    public static IReadOnlyList<DateRange> EffectiveOccupancy(
        UnitId unit,
        IEnumerable<CalendarBlock> blocks)
    {
        ArgumentNullException.ThrowIfNull(blocks);

        return DateRanges.Normalize(OccupyingBlocks(unit, blocks).Select(block => block.Range));
    }

    /// <summary>
    /// Bölmənin doluluğuna təsir edən bloklar — <b>filtrlənmiş, amma birləşdirilməmiş</b>.
    /// </summary>
    /// <remarks>
    /// Ayrıca verilir, çünki ixrac blokları mənbəyinə görə süzməlidir (ADR-0004),
    /// bu isə yalnız birləşdirmədən <b>əvvəl</b> mümkündür.
    /// </remarks>
    public static IEnumerable<CalendarBlock> OccupyingBlocks(
        UnitId unit,
        IEnumerable<CalendarBlock> blocks)
    {
        ArgumentNullException.ThrowIfNull(blocks);

        var sources = UnitHierarchy.OccupancySources(unit).ToHashSet();

        return blocks.Where(block => sources.Contains(block.Unit));
    }

    /// <summary>
    /// Bölmə verilən aralıqda satıla bilərmi.
    /// </summary>
    /// <remarks>
    /// Aralığın bir gecəsi belə dolu olsa, cavab <c>false</c>-dur.
    /// </remarks>
    public static bool IsAvailable(UnitId unit, DateRange range, IEnumerable<CalendarBlock> blocks) =>
        !DateRanges.OverlapsAny(EffectiveOccupancy(unit, blocks), range);

    /// <summary>
    /// Verilən gün bölmə üçün dolu sayılırmı.
    /// </summary>
    public static bool IsOccupiedOn(UnitId unit, DateOnly day, IEnumerable<CalendarBlock> blocks) =>
        DateRanges.Covers(EffectiveOccupancy(unit, blocks), day);

    /// <summary>
    /// Bu bölməni bloklamaq <b>başqa hansı bölmələri</b> bağlayacaq — özü daxil.
    /// </summary>
    /// <remarks>
    /// Admin paneldəki "təsir önizləməsi" üçündür (ARCHITECTURE §8).
    /// Təsadüfi geniş bloklama bu layihədə ən bahalı səhvdir, ona görə
    /// yazmazdan əvvəl nə bağlanacağı göstərilir.
    /// </remarks>
    public static IReadOnlyList<UnitId> UnitsClosedByBlocking(UnitId unit) =>
        UnitHierarchy.OccupancySources(unit);
}
