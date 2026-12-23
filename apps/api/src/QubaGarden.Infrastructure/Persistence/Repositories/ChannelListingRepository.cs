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
    /// <remarks>
    /// Mərhələ 5-də tətbiq olunur: token hash-lənib sabit vaxtlı müqayisə ilə axtarılmalıdır
    /// (SECURITY.md). Yarımçıq — məsələn hash-siz bərabərlik — yazmaqdansa açıq saxlanılır:
    /// səhv tətbiq gizli feed-i hər kəsə açardı.
    /// </remarks>
    public Task<ChannelListing?> FindByExportTokenAsync(string token, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        throw new NotSupportedException(
            "İxrac tokeni ilə axtarış Mərhələ 5-də tətbiq olunur — token hash-ləməsi hələ yoxdur.");
    }
}
