using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Tests.Support;

/// <summary>
/// Yaddaşda işləyən blok mənbəyi.
/// </summary>
/// <remarks>
/// Real repozitoriyanın davranışını təqlid edir: yalnız istənilən bölmələrin və
/// pəncərəyə <b>toxunan</b> bloklarını qaytarır. Use case-in artıq blok yükləmədiyini
/// yoxlamaq üçün sorğuları da yadda saxlayır.
/// </remarks>
internal sealed class FakeBlockReader(params CalendarBlock[] blocks) : IBlockReader
{
    private readonly CalendarBlock[] _blocks = blocks;

    public List<(IReadOnlyCollection<UnitId> Units, DateRange Window)> Calls { get; } = [];

    public Task<IReadOnlyList<CalendarBlock>> GetBlocksAsync(
        IReadOnlyCollection<UnitId> units,
        DateRange window,
        CancellationToken cancellationToken)
    {
        Calls.Add((units, window));

        IReadOnlyList<CalendarBlock> result =
        [
            .. _blocks.Where(block => units.Contains(block.Unit) && block.Range.Overlaps(window)),
        ];

        return Task.FromResult(result);
    }
}
