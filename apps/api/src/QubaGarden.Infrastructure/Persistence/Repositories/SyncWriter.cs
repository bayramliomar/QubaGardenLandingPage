using Microsoft.EntityFrameworkCore;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Channels;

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
            await ReplaceClosuresAsync(sync, cancellationToken).ConfigureAwait(false);

            // Tək SaveChanges = tək tranzaksiya.
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            // Uğursuz yazının qalığı növbəti elanın yazısına qarışmamalıdır.
            context.ChangeTracker.Clear();
        }
    }

    /// <summary>Hər 2 dəqiqədə eyni sətirlər yenidən yazılmasın deyə yalnız fərq yazılır.</summary>
    private async Task ReplaceClosuresAsync(ListingSync sync, CancellationToken cancellationToken)
    {
        var saved = await context.PlatformClosures
            .Where(closure => closure.ListingId == sync.ListingId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        context.PlatformClosures.RemoveRange(saved.Where(closure => !sync.Closures.Contains(closure.Range)));
        context.PlatformClosures.AddRange(sync.Closures
            .Except(saved.Select(closure => closure.Range))
            .Select(range => PlatformClosure.Create(sync.ListingId, range)));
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
