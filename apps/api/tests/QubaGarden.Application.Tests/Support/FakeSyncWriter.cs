using QubaGarden.Application.Abstractions;

namespace QubaGarden.Application.Tests.Support;

internal sealed class FakeSyncWriter : ISyncWriter
{
    public List<ListingSync> Applied { get; } = [];

    public List<string> Failures { get; } = [];

    public Task ApplyAsync(ListingSync sync, CancellationToken cancellationToken)
    {
        Applied.Add(sync);
        return Task.CompletedTask;
    }

    public Task RecordFailureAsync(Guid listingId, string reason, CancellationToken cancellationToken)
    {
        Failures.Add(reason);
        return Task.CompletedTask;
    }
}
