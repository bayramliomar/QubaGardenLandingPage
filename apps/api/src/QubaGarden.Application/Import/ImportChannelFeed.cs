using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;

namespace QubaGarden.Application.Import;

/// <summary>
/// Bir elanın feed-ini çəkir, parse edir və nə dəyişməli olduğunu hesablayır.
/// </summary>
/// <remarks>
/// <para>
/// Yalnız hesablayır: konstruktoruna yazıcı ötürülmür. Planı bazaya
/// <see cref="ApplyImport"/> yazır.
/// </para>
/// <para>
/// <b>Uğursuz çəkilişdə plan qurulmur.</b> Şəbəkə xətası rezervasiyanın ləğvi deyil.
/// Yalnız uğurlu çəkiliş + uğurlu parse silməyə əsas verir (SECURITY.md §9).
/// </para>
/// </remarks>
public sealed class ImportChannelFeed(
    IBlockReader blocks,
    ICalendarFeedClient feedClient,
    IIcsParser parser)
{
    private readonly IBlockReader _blocks = blocks ?? throw new ArgumentNullException(nameof(blocks));

    private readonly ICalendarFeedClient _feedClient =
        feedClient ?? throw new ArgumentNullException(nameof(feedClient));

    private readonly IIcsParser _parser = parser ?? throw new ArgumentNullException(nameof(parser));

    /// <summary>
    /// Elanın feed-ini oxuyub plan qaytarır. Heç nə yazmır.
    /// </summary>
    /// <param name="listing">Oxunacaq elan.</param>
    /// <param name="window">Müqayisə pəncərəsi.</param>
    /// <param name="cancellationToken">Ləğv tokeni.</param>
    public async Task<ImportOutcome> ExecuteAsync(
        ChannelListing listing,
        DateRange window,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(listing);

        IReadOnlyList<ImportedEvent> events;
        IReadOnlyList<DateRange> closures;

        try
        {
            var ics = await _feedClient.FetchAsync(listing, cancellationToken).ConfigureAwait(false);
            events = _parser.Parse(ics);
            closures = _parser.ParseClosures(ics);
        }
        catch (OperationCanceledException)
        {
            // Dayandırma xətası deyil — yuxarıya ötürülür, "uğursuz feed" kimi yazılmır.
            throw;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return ImportOutcome.Failure(listing, error.Message);
        }

        var existing = await _blocks
            .GetBlocksAsync([listing.Unit], window, cancellationToken)
            .ConfigureAwait(false);

        var plan = BlockReconciler.Plan(listing.Unit, listing.Channel, existing, InWindow(events, window));

        return ImportOutcome.Success(listing, plan, events.Count) with
        {
            Closures = [.. closures.Where(range => range.Overlaps(window))],
        };
    }

    /// <summary>
    /// Pəncərədən kənar hadisələri çıxarır.
    /// </summary>
    /// <remarks>
    /// Vacibdir: pəncərədən kənar blok bazadan oxunmur, ona görə feed-dəki qarşılığı
    /// "yeni" sayılıb hər çəkilişdə təkrar əlavə edilərdi.
    /// </remarks>
    private static List<ImportedEvent> InWindow(IEnumerable<ImportedEvent> events, DateRange window) =>
        [.. events.Where(incoming => incoming.Range.Overlaps(window))];
}
