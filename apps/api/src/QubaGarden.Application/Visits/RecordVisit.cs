using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Alerts;
using QubaGarden.Domain.Visits;

namespace QubaGarden.Application.Visits;

/// <summary>Saytın açılmasını və sonrakı yenilənməsini yazır.</summary>
public sealed class RecordVisit(IVisitStore store, TimeProvider timeProvider)
{
    /// <summary>Ünvan açıqdır və hər kəs yaza bilər: saxta sorğular bazanı doldura bilməməlidir.</summary>
    public const int MaxPerDay = 5000;

    public async Task ExecuteAsync(
        Guid id, int seconds, IReadOnlyCollection<string> actions, IReadOnlyCollection<string> steps, string? country, string? address,
        CancellationToken cancellationToken = default)
    {
        // İkinci cəhd: açılış və bağlanış sorğusu eyni anda gələ bilər.
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var visit = await store.FindAsync(id, cancellationToken).ConfigureAwait(false);

            if (visit is null)
            {
                var now = timeProvider.GetUtcNow();
                var day = BakuTime.DayOf(now);

                if (await store.CountAsync(day, cancellationToken).ConfigureAwait(false) >= MaxPerDay)
                {
                    return;
                }

                var known = address is not null
                    && await store.IsKnownAsync(day, address, cancellationToken).ConfigureAwait(false);
                var isOwner = address is not null
                    && await store.IsOwnerAsync(address, now - OwnerAddress.Window, cancellationToken).ConfigureAwait(false);
                visit = SiteVisit.Start(id, now, day, country, address, !known, isOwner);
                visit.Update(seconds, actions, steps);

                if (await store.AddAsync(visit, cancellationToken).ConfigureAwait(false))
                {
                    return;
                }

                continue;
            }

            visit.Update(seconds, actions, steps);
            await store.SaveAsync(cancellationToken).ConfigureAwait(false);
            return;
        }
    }
}
