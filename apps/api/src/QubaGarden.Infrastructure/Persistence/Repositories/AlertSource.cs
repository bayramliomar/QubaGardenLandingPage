using Microsoft.EntityFrameworkCore;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Audit;

namespace QubaGarden.Infrastructure.Persistence.Repositories;

internal sealed class AlertSource(QubaGardenDbContext context) : IAlertSource
{
    public async Task<IReadOnlyList<AuditEntry>> GetEventsAsync(
        IReadOnlyCollection<string> actions, DateTimeOffset after, DateTimeOffset until, CancellationToken cancellationToken) =>
        await context.AuditLog.AsNoTracking()
            .Where(entry => entry.OccurredAt > after && entry.OccurredAt <= until && actions.Contains(entry.Action))
            .OrderBy(entry => entry.OccurredAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    // Yalnız üç sütun: botun baza istifadəçisi link hash-lərini oxuya bilmir.
    public async Task<IReadOnlyList<FeedStatus>> GetFeedsAsync(CancellationToken cancellationToken) =>
        await context.Listings.AsNoTracking()
            .Where(listing => listing.IsActive)
            .OrderBy(listing => listing.Channel)
            .ThenBy(listing => listing.Unit)
            .Select(listing => new FeedStatus(listing.Channel, listing.Unit, listing.LastSyncedAt))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
}
