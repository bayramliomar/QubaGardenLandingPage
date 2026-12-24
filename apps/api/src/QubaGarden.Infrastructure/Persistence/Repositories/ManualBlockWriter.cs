using Microsoft.EntityFrameworkCore;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Common;

namespace QubaGarden.Infrastructure.Persistence.Repositories;

internal sealed class ManualBlockWriter(QubaGardenDbContext context) : IManualBlockWriter
{
    public async Task ApplyAsync(
        IReadOnlyList<CalendarBlock> toAdd,
        IReadOnlyList<CalendarBlock> toRemove,
        AuditEntry audit,
        CancellationToken cancellationToken)
    {
        if (toAdd.Concat(toRemove).Any(block => block.IsOwnedBySync))
        {
            throw new InvalidOperationException("Platforma bloku paneldən dəyişdirilə bilməz.");
        }

        context.Blocks.RemoveRange(toRemove);
        context.Blocks.AddRange(toAdd);
        context.AuditLog.Add(audit);

        try
        {
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DomainException("Təqvim bu arada dəyişib. Səhifəni yeniləyin.");
        }
    }
}
