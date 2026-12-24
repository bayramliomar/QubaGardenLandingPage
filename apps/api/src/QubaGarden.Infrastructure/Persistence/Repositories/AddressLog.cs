using Microsoft.EntityFrameworkCore;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Audit;

namespace QubaGarden.Infrastructure.Persistence.Repositories;

internal sealed class AddressLog(QubaGardenDbContext context) : IAddressLog
{
    public async Task<IReadOnlyList<AuditEntry>> GetAsync(
        string? client, IReadOnlyCollection<string> actions, DateTimeOffset since, CancellationToken cancellationToken) =>
        await context.AuditLog.AsNoTracking()
            .Where(entry => actions.Contains(entry.Action) && (client == null || entry.Details == client) && entry.OccurredAt >= since)
            .OrderBy(entry => entry.OccurredAt)
            .ThenBy(entry => entry.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    public async Task AddAsync(AuditEntry entry, CancellationToken cancellationToken)
    {
        context.AuditLog.Add(entry);
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
