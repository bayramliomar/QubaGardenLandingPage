using Microsoft.EntityFrameworkCore;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Channels;

namespace QubaGarden.Infrastructure.Persistence.Repositories;

/// <summary>Platforma elanlarını oxuyur.</summary>
internal sealed class ChannelListingRepository(QubaGardenDbContext context) : IChannelListingReader
{
    private readonly QubaGardenDbContext _context =
        context ?? throw new ArgumentNullException(nameof(context));

    /// <inheritdoc />
    public async Task<IReadOnlyList<ChannelListing>> GetActiveAsync(CancellationToken cancellationToken) =>
        await _context.Listings
            .AsNoTracking()
            .Where(listing => listing.IsActive)
            .OrderBy(listing => listing.Channel)
            .ThenBy(listing => listing.Unit)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    /// <inheritdoc />
    public async Task<ChannelListing?> FindByExportTokenAsync(string token, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        // Bazaya token deyil, hash-i gedir.
        var hash = ExportTokens.Hash(token);

        var listing = await _context.Listings
            .AsNoTracking()
            .SingleOrDefaultAsync(l => l.ExportTokenHash == hash, cancellationToken)
            .ConfigureAwait(false);

        return listing?.ExportTokenHash is { } stored && ExportTokens.Matches(stored, hash) ? listing : null;
    }
}
