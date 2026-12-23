using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Calendar;

/// <summary>Bloklanacaq elan — hansı platformada, hansı bölmə.</summary>
public sealed record AffectedListing(Channel Channel, UnitId Unit, string ExternalId);

/// <summary>
/// Blok yazılsa nə bağlanacağının önizləməsi.
/// </summary>
/// <param name="Unit">Bloklanacaq bölmə.</param>
/// <param name="Range">Bloklanacaq aralıq.</param>
/// <param name="ClosedUnits">Bağlanacaq bölmələr — <paramref name="Unit"/> daxil.</param>
/// <param name="ClosedListings">Bağlanacaq platforma elanları.</param>
/// <param name="AlreadyOccupied">Aralığın bir hissəsi onsuz da doludurmu.</param>
/// <param name="Nights">Gecə sayı — uzun aralıqlar ayrıca təsdiq tələb edir.</param>
public sealed record BlockImpact(
    UnitId Unit,
    DateRange Range,
    IReadOnlyList<UnitId> ClosedUnits,
    IReadOnlyList<AffectedListing> ClosedListings,
    bool AlreadyOccupied,
    int Nights)
{
    /// <summary>CLAUDE.md: 7 gündən uzun aralığın bloklanması təsdiq tələb edir.</summary>
    public const int ApprovalThresholdNights = 7;

    /// <summary>Bu blok ayrıca təsdiq tələb edirmi.</summary>
    public bool NeedsExplicitApproval => Nights > ApprovalThresholdNights;
}

/// <summary>
/// Blok yazılmazdan <b>əvvəl</b> nəyin bağlanacağını hesablayır.
/// </summary>
/// <remarks>
/// <para>
/// Heç nə yazmır — yalnız oxuyur. ARCHITECTURE §8: təsadüfi geniş bloklama
/// bu layihədə ən bahalı səhvdir, ona görə admin təsdiqləməzdən əvvəl
/// nəticəni görür:
/// </para>
/// <para>
/// <i>3–5 yanvar, 1-ci mərtəbə bloklanacaq. Bu həm də bağlayacaq:
/// Airbnb 1-ci mərtəbə · Airbnb bütün ev · Booking 1-ci mərtəbə · VRBO 1-ci mərtəbə.</i>
/// </para>
/// </remarks>
public sealed class PreviewBlockImpact(IBlockReader blocks, IChannelListingReader listings)
{
    private readonly IBlockReader _blocks = blocks ?? throw new ArgumentNullException(nameof(blocks));

    private readonly IChannelListingReader _listings =
        listings ?? throw new ArgumentNullException(nameof(listings));

    public async Task<BlockImpact> ExecuteAsync(
        UnitId unit,
        DateRange range,
        CancellationToken cancellationToken = default)
    {
        var closedUnits = OccupancyCalculator.UnitsClosedByBlocking(unit);

        var existing = await _blocks
            .GetBlocksAsync(closedUnits, range, cancellationToken)
            .ConfigureAwait(false);

        var active = await _listings.GetActiveAsync(cancellationToken).ConfigureAwait(false);

        var closedListings = active
            .Where(listing => closedUnits.Contains(listing.Unit))
            .Select(listing => new AffectedListing(listing.Channel, listing.Unit, listing.ExternalId))
            .ToList();

        return new BlockImpact(
            unit,
            range,
            closedUnits,
            closedListings,
            AlreadyOccupied: !OccupancyCalculator.IsAvailable(unit, range, existing),
            Nights: range.Nights);
    }
}
