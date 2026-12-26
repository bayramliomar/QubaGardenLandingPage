using Microsoft.EntityFrameworkCore;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Common;

namespace QubaGarden.Infrastructure.Persistence.Repositories;

/// <inheritdoc />
internal sealed class PlatformClosureReader(QubaGardenDbContext context) : IPlatformClosureReader
{
    public async Task<IReadOnlyList<ClosedByPlatform>> GetAsync(DateRange window, CancellationToken cancellationToken)
    {
        var rows = await context.PlatformClosures
            .AsNoTracking()
            .Where(closure => closure.Range.Start < window.End && closure.Range.End > window.Start)
            .Join(
                context.Listings.Where(listing => listing.IsActive),
                closure => closure.ListingId,
                listing => listing.Id,
                (closure, listing) => new { listing.Channel, listing.Unit, closure.Range.Start, closure.Range.End })
            .OrderBy(row => row.Start)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return [.. rows.Select(row => new ClosedByPlatform(row.Channel, row.Unit, new DateRange(row.Start, row.End)))];
    }
}
