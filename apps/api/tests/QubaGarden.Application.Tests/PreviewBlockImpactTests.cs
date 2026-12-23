using QubaGarden.Application.Calendar;
using QubaGarden.Application.Tests.Support;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;
using Shouldly;
using Xunit;

namespace QubaGarden.Application.Tests;

/// <summary>
/// ARCHITECTURE §8 — admin blok yazmazdan əvvəl nəyin bağlanacağını görməlidir.
/// </summary>
public sealed class PreviewBlockImpactTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static DateRange R(int start, int end) =>
        new(new DateOnly(2027, 1, start), new DateOnly(2027, 1, end));

    private static ChannelListing Listing(Channel channel, UnitId unit) =>
        ChannelListing.Create(channel, unit, $"{channel}-{unit}", Now);

    private static readonly ChannelListing[] AllListings =
    [
        Listing(Channel.Airbnb, UnitId.Floor1),
        Listing(Channel.Airbnb, UnitId.Floor2),
        Listing(Channel.Airbnb, UnitId.WholeHouse),
        Listing(Channel.Booking, UnitId.Floor1),
        Listing(Channel.Booking, UnitId.Floor2),
        Listing(Channel.Vrbo, UnitId.Floor1),
    ];

    private static PreviewBlockImpact Preview(
        CalendarBlock[]? blocks = null,
        ChannelListing[]? listings = null) =>
        new(new FakeBlockReader(blocks ?? []), new FakeChannelListingReader(listings ?? AllListings));

    [Fact]
    public async Task Mertebe_bloklananda_butun_ev_de_baglanir()
    {
        var impact = await Preview().ExecuteAsync(UnitId.Floor1, R(3, 5));

        impact.ClosedUnits.ShouldBe([UnitId.Floor1, UnitId.WholeHouse], ignoreOrder: true);
        impact.ClosedUnits.ShouldNotContain(UnitId.Floor2);
    }

    [Fact]
    public async Task Baglanacaq_elanlar_sadalanir()
    {
        var impact = await Preview().ExecuteAsync(UnitId.Floor1, R(3, 5));

        // Floor1 + WholeHouse elanları; Floor2 elanları toxunulmur.
        impact.ClosedListings
            .Select(listing => (listing.Channel, listing.Unit))
            .ShouldBe(
                [
                    (Channel.Airbnb, UnitId.Floor1),
                    (Channel.Airbnb, UnitId.WholeHouse),
                    (Channel.Booking, UnitId.Floor1),
                    (Channel.Vrbo, UnitId.Floor1),
                ],
                ignoreOrder: true);
    }

    [Fact]
    public async Task Butun_ev_bloklananda_her_uc_bolmenin_elanlari_baglanir()
    {
        var impact = await Preview().ExecuteAsync(UnitId.WholeHouse, R(3, 5));

        impact.ClosedUnits.Count.ShouldBe(3);
        impact.ClosedListings.Count.ShouldBe(AllListings.Length);
    }

    [Fact]
    public async Task Deaktiv_elan_sadalanmir()
    {
        var inactive = Listing(Channel.Vrbo, UnitId.Floor1);
        inactive.Deactivate();

        var impact = await Preview(listings: [Listing(Channel.Airbnb, UnitId.Floor1), inactive])
            .ExecuteAsync(UnitId.Floor1, R(3, 5));

        impact.ClosedListings.ShouldHaveSingleItem();
        impact.ClosedListings[0].Channel.ShouldBe(Channel.Airbnb);
    }

    [Fact]
    public async Task Onsuz_da_dolu_aralig_isarelenir()
    {
        var existing = CalendarBlock.CreateImported(
            UnitId.Floor1, R(4, 6), Channel.Airbnb, "uid-1", Now);

        var impact = await Preview([existing]).ExecuteAsync(UnitId.Floor1, R(3, 5));

        impact.AlreadyOccupied.ShouldBeTrue();
    }

    [Fact]
    public async Task Bos_araliq_dolu_isarelenmir()
    {
        var impact = await Preview().ExecuteAsync(UnitId.Floor1, R(3, 5));

        impact.AlreadyOccupied.ShouldBeFalse();
    }

    [Fact]
    public async Task Gece_sayi_hesablanir()
    {
        var impact = await Preview().ExecuteAsync(UnitId.Floor1, R(3, 5));

        impact.Nights.ShouldBe(2);
    }

    [Theory]
    [InlineData(7, false)]
    [InlineData(8, true)]
    public async Task Uzun_araliq_ayrica_tesdiq_teleb_edir(int nights, bool needsApproval)
    {
        // CLAUDE.md: 7 gündən uzun aralığın bloklanması təsdiq tələb edir.
        var impact = await Preview().ExecuteAsync(UnitId.Floor1, R(3, 3 + nights));

        impact.NeedsExplicitApproval.ShouldBe(needsApproval);
    }

    [Fact]
    public async Task Onizleme_hec_ne_yazmir()
    {
        var reader = new FakeBlockReader();
        var useCase = new PreviewBlockImpact(reader, new FakeChannelListingReader(AllListings));

        await useCase.ExecuteAsync(UnitId.Floor1, R(3, 5));

        // IBlockWriter ümumiyyətlə verilmir — yazmaq texniki olaraq mümkün deyil (ISP).
        reader.Calls.ShouldHaveSingleItem();
    }

    [Fact]
    public void Asililiqlar_olmadan_qurulmur()
    {
        Should.Throw<ArgumentNullException>(
            () => new PreviewBlockImpact(null!, new FakeChannelListingReader()));
        Should.Throw<ArgumentNullException>(
            () => new PreviewBlockImpact(new FakeBlockReader(), null!));
    }
}
