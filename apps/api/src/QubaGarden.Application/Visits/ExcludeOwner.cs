using System.Collections.Concurrent;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Visits;

namespace QubaGarden.Application.Visits;

/// <summary>Panelə girilən ünvandan sayta girişləri statistikadan çıxarır. Girişlər silinmir.</summary>
public sealed class ExcludeOwner(IOwnerVisits visits, OwnerSightings sightings, TimeProvider timeProvider)
{
    public async Task ExecuteAsync(string address, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        if (sightings.IsRecent(address, now))
        {
            return;
        }

        await visits.MarkAsync(address, now, now - OwnerAddress.Window, cancellationToken).ConfigureAwait(false);
        sightings.Add(address, now);
    }
}

/// <summary>Panelin hər sorğusunda bazaya yazmamaq üçün: yeni girişləri onsuz da <see cref="RecordVisit"/> tanıyır.</summary>
public sealed class OwnerSightings
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    private readonly ConcurrentDictionary<string, DateTimeOffset> _seen = new(StringComparer.Ordinal);

    public bool IsRecent(string address, DateTimeOffset now) => _seen.TryGetValue(address, out var last) && now - last < Interval;

    public void Add(string address, DateTimeOffset now) => _seen[address] = now;
}
