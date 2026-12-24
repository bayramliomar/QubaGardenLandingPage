using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Common;

namespace QubaGarden.Application.Import;

/// <summary>Bir dövrə: bütün aktiv elanların feed-ini ardıcıl oxuyub bazaya yazır.</summary>
/// <remarks>
/// Bir elanın xətası digərlərini dayandırmır — Airbnb cavab verməyəndə Booking oxunmalıdır.
/// </remarks>
public sealed class ImportAllFeeds(
    IChannelListingReader listings,
    ImportChannelFeed importFeed,
    ApplyImport applyImport,
    TimeProvider timeProvider)
{
    /// <summary>Keçmişə baxış — hazırda davam edən rezervasiyalar da görünsün.</summary>
    private const int DaysBack = 30;

    /// <summary>Gələcəyə baxış — iki il.</summary>
    private const int DaysAhead = 730;

    public async Task<IReadOnlyList<ImportOutcome>> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var window = new DateRange(today.AddDays(-DaysBack), today.AddDays(DaysAhead));

        var active = await listings.GetActiveAsync(cancellationToken).ConfigureAwait(false);
        var outcomes = new List<ImportOutcome>(active.Count);

        foreach (var listing in active)
        {
            try
            {
                var outcome = await importFeed
                    .ExecuteAsync(listing, window, cancellationToken)
                    .ConfigureAwait(false);

                outcomes.Add(await applyImport
                    .ExecuteAsync(listing, outcome, cancellationToken)
                    .ConfigureAwait(false));
            }
            catch (Exception error) when (error is not OperationCanceledException and not OutOfMemoryException)
            {
                outcomes.Add(ImportOutcome.Failure(listing, error.Message));
            }
        }

        return outcomes;
    }
}
