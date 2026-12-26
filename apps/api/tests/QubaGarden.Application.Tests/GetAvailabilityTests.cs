using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Availability;
using QubaGarden.Application.Tests.Support;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;
using Shouldly;
using Xunit;

namespace QubaGarden.Application.Tests;

public sealed class GetAvailabilityTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly DateRange January =
        new(new DateOnly(2027, 1, 1), new DateOnly(2027, 2, 1));

    private static DateRange R(int start, int end) =>
        new(new DateOnly(2027, 1, start), new DateOnly(2027, 1, end));

    private static CalendarBlock Block(UnitId unit, DateRange range, Channel channel = Channel.Airbnb) =>
        CalendarBlock.CreateImported(unit, range, channel, $"uid-{unit}-{channel}-{range}", Now);

    [Fact]
    public async Task Bolmenin_oz_bloku_qaytarilir()
    {
        var reader = new FakeBlockReader(Block(UnitId.Floor1, R(10, 12)));

        var result = await new GetAvailability(reader, new FakeClosures(), TimeProvider.System).ForUnitAsync(UnitId.Floor1, January);

        result.Unit.ShouldBe(UnitId.Floor1);
        result.Window.ShouldBe(January);
        result.OccupiedRanges.ShouldBe([R(10, 12)]);
    }

    [Fact]
    public async Task Valideyn_ve_ovlad_bloklari_yuklenir_qardas_yox()
    {
        var reader = new FakeBlockReader();

        await new GetAvailability(reader, new FakeClosures(), TimeProvider.System).ForUnitAsync(UnitId.Floor1, January);

        reader.Calls.ShouldHaveSingleItem();
        reader.Calls[0].Units.ShouldBe([UnitId.Floor1, UnitId.WholeHouse], ignoreOrder: true);
        reader.Calls[0].Units.ShouldNotContain(UnitId.Floor2);
    }

    [Fact]
    public async Task Butun_ev_bloku_mertebeni_baglayir()
    {
        var reader = new FakeBlockReader(Block(UnitId.WholeHouse, R(10, 12)));

        var result = await new GetAvailability(reader, new FakeClosures(), TimeProvider.System).ForUnitAsync(UnitId.Floor1, January);

        result.OccupiedRanges.ShouldBe([R(10, 12)]);
    }

    [Fact]
    public async Task Qardasin_bloku_sizmir()
    {
        var reader = new FakeBlockReader(Block(UnitId.Floor2, R(10, 12)));

        var result = await new GetAvailability(reader, new FakeClosures(), TimeProvider.System).ForUnitAsync(UnitId.Floor1, January);

        result.OccupiedRanges.ShouldBeEmpty();
    }

    [Fact]
    public async Task Pencereden_kenar_bloklar_qaytarilmir()
    {
        var reader = new FakeBlockReader(
            Block(UnitId.Floor1, new DateRange(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5))));

        var result = await new GetAvailability(reader, new FakeClosures(), TimeProvider.System).ForUnitAsync(UnitId.Floor1, January);

        result.OccupiedRanges.ShouldBeEmpty();
    }

    [Fact]
    public async Task Platformada_bagli_gun_doludur_amma_butun_evden_mertebeye_kecmir()
    {
        var closures = new FakeClosures(
            new ClosedByPlatform(Channel.Vrbo, UnitId.Floor1, R(5, 7)),
            new ClosedByPlatform(Channel.Airbnb, UnitId.WholeHouse, R(20, 22)));

        var results = await new GetAvailability(new FakeBlockReader(), closures, TimeProvider.System).ForAllUnitsAsync(January);

        results.Single(r => r.Unit == UnitId.Floor1).OccupiedRanges.ShouldBe([R(5, 7)]);
        results.Single(r => r.Unit == UnitId.Floor2).OccupiedRanges.ShouldBeEmpty();
        results.Single(r => r.Unit == UnitId.WholeHouse).OccupiedRanges.ShouldBe([R(5, 7), R(20, 22)]);
    }

    [Fact]
    public async Task Pencereye_qismen_dusen_blok_daxil_edilir()
    {
        // 28 dekabr – 3 yanvar: yanvar pəncərəsində görünməsə 1–2 yanvar boş sayılar.
        var crossing = new DateRange(new DateOnly(2026, 12, 28), new DateOnly(2027, 1, 3));
        var reader = new FakeBlockReader(Block(UnitId.Floor1, crossing));

        var result = await new GetAvailability(reader, new FakeClosures(), TimeProvider.System).ForUnitAsync(UnitId.Floor1, January);

        result.OccupiedRanges.ShouldBe([crossing]);
    }

    [Fact]
    public async Task Butun_bolmeler_tek_sorgu_ile_yuklenir()
    {
        var reader = new FakeBlockReader(
            Block(UnitId.Floor1, R(5, 7)),
            Block(UnitId.Floor2, R(20, 22)));

        var results = await new GetAvailability(reader, new FakeClosures(), TimeProvider.System).ForAllUnitsAsync(January);

        reader.Calls.ShouldHaveSingleItem("hər bölmə üçün ayrıca sorğu eyni sətirləri təkrar oxuyardı");

        results.Count.ShouldBe(3);
        results.Single(r => r.Unit == UnitId.Floor1).OccupiedRanges.ShouldBe([R(5, 7)]);
        results.Single(r => r.Unit == UnitId.Floor2).OccupiedRanges.ShouldBe([R(20, 22)]);
        results.Single(r => r.Unit == UnitId.WholeHouse).OccupiedRanges.ShouldBe([R(5, 7), R(20, 22)]);
    }

    [Fact]
    public void Reader_olmadan_qurulmur()
    {
        Should.Throw<ArgumentNullException>(() => new GetAvailability(null!, new FakeClosures(), TimeProvider.System));
    }
}
