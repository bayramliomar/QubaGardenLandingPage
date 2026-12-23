using Microsoft.EntityFrameworkCore;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Infrastructure.Persistence.Repositories;

/// <summary>Blokları oxuyur. Yazma ayrıca interfeysdədir (ISP).</summary>
internal sealed class BlockRepository(QubaGardenDbContext context) : IBlockReader
{
    private readonly QubaGardenDbContext _context =
        context ?? throw new ArgumentNullException(nameof(context));

    /// <inheritdoc />
    public async Task<IReadOnlyList<CalendarBlock>> GetBlocksAsync(
        IReadOnlyCollection<UnitId> units,
        DateRange window,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(units);

        if (units.Count == 0)
        {
            return [];
        }

        var unitList = units.Distinct().ToArray();

        // Üst-üstə düşmə şərti, yarıaçıq aralıq üçün:
        //   start_date < window.End AND end_date > window.Start
        // Toxunan aralıqlar (çıxış = giriş günü) qəsdən kənarda qalır.
        // Qismən düşən bloklar daxildir — 28 dekabr – 3 yanvar rezervasiyası
        // yanvar pəncərəsində görünməlidir.
        return await _context.Blocks
            .AsNoTracking()
            .Where(block =>
                unitList.Contains(block.Unit)
                && block.Range.Start < window.End
                && block.Range.End > window.Start)
            .OrderBy(block => block.Range.Start)
            .ThenBy(block => block.Range.End)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
