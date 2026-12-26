using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Common;

namespace QubaGarden.Application.Tests.Support;

internal sealed class FakeClosures(params ClosedByPlatform[] closures) : IPlatformClosureReader
{
    public Task<IReadOnlyList<ClosedByPlatform>> GetAsync(DateRange window, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ClosedByPlatform>>([.. closures.Where(closure => closure.Range.Overlaps(window))]);
}
