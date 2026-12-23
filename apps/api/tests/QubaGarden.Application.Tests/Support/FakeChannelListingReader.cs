using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Channels;

namespace QubaGarden.Application.Tests.Support;

internal sealed class FakeChannelListingReader(params ChannelListing[] listings) : IChannelListingReader
{
    private readonly ChannelListing[] _listings = listings;

    public Task<ChannelListing?> FindByExportTokenAsync(string token, CancellationToken cancellationToken) =>
        Task.FromResult<ChannelListing?>(null);

    public Task<IReadOnlyList<ChannelListing>> GetActiveAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<ChannelListing> active = [.. _listings.Where(listing => listing.IsActive)];
        return Task.FromResult(active);
    }
}
