using Microsoft.EntityFrameworkCore;
using QubaGarden.Application.Abstractions;

namespace QubaGarden.Infrastructure.Persistence.Repositories;

/// <summary>Sinxronizasiyanın nəticəsini yazır.</summary>
internal sealed class SyncWriter(QubaGardenDbContext context) : ISyncWriter
{
    private const int MaxErrorLength = 2000;

    /// <inheritdoc />
    public async Task ApplyAsync(ListingSync sync, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(sync);

        if (sync.ToRemove.Any(block => !block.IsOwnedBySync))
        {
            throw new InvalidOperationException("Əl ilə qoyulmuş blok sinxronizasiya ilə silinə bilməz.");
        }

        try
        {
            var listing = await context.Listings
                .SingleAsync(l => l.Id == sync.ListingId, cancellationToken)
                .ConfigureAwait(false);

            listing.MarkSyncSucceeded(sync.At);
            context.Blocks.RemoveRange(sync.ToRemove);
            context.Blocks.AddRange(sync.ToAdd);
            context.AuditLog.AddRange(sync.Audit);

            // Tək SaveChanges = tək tranzaksiya.
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            // Uğursuz yazının qalığı növbəti elanın yazısına qarışmamalıdır.
            context.ChangeTracker.Clear();
        }
    }

    /// <inheritdoc />
    public async Task RecordFailureAsync(Guid listingId, string reason, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        try
        {
            var listing = await context.Listings
                .SingleAsync(l => l.Id == listingId, cancellationToken)
                .ConfigureAwait(false);

            listing.MarkSyncFailed(reason.Length > MaxErrorLength ? reason[..MaxErrorLength] : reason);
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            context.ChangeTracker.Clear();
        }
    }
}
