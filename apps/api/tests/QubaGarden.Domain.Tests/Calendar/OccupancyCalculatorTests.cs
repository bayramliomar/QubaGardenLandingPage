using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;
using Shouldly;
using Xunit;

namespace QubaGarden.Domain.Tests.Calendar;

/// <summary>
/// Layihənin ən kritik məntiqi: <c>WholeHouse ⊃ { Floor1, Floor2 }</c>.
/// Səhv hesablama ya ikiqat rezervasiya, ya da satılmayan boş gün deməkdir.
/// </summary>
public sealed class OccupancyCalculatorTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static DateRange R(int start, int end) =>
        new(new DateOnly(2027, 1, start), new DateOnly(2027, 1, end));

    private static CalendarBlock Imported(UnitId unit, DateRange range, Channel channel = Channel.Airbnb) =>
        CalendarBlock.CreateImported(unit, range, channel, $"uid-{unit}-{range}", Now);

    private static CalendarBlock Manual(UnitId unit, DateRange range) =>
        CalendarBlock.CreateManual(unit, range, "admin", Now);

    [Fact]
    public void Blok_yoxdursa_her_sey_bosdur()
    {
        foreach (var unit in UnitHierarchy.All)
        {
            OccupancyCalculator.EffectiveOccupancy(unit, []).ShouldBeEmpty();
        }
    }

    [Fact]
    public void Oz_bloku_bolmeni_baglayir()
    {
        CalendarBlock[] blocks = [Imported(UnitId.Floor1, R(10, 12))];

        OccupancyCalculator.EffectiveOccupancy(UnitId.Floor1, blocks).ShouldBe([R(10, 12)]);
    }

    // ── Qayda 1: övlad dolu → valideyn dolu ───────────────────────────────

    [Theory]
    [InlineData(UnitId.Floor1)]
    [InlineData(UnitId.Floor2)]
    public void Mertebe_tutulanda_butun_ev_satila_bilmez(UnitId floor)
    {
        CalendarBlock[] blocks = [Imported(floor, R(10, 12))];

        OccupancyCalculator.EffectiveOccupancy(UnitId.WholeHouse, blocks)
            .ShouldBe([R(10, 12)]);
    }

    // ── Qayda 2: valideyn dolu → bütün övladlar dolu ──────────────────────

    [Fact]
    public void Butun_ev_tutulanda_her_iki_mertebe_baglanir()
    {
        CalendarBlock[] blocks = [Imported(UnitId.WholeHouse, R(10, 12))];

        OccupancyCalculator.EffectiveOccupancy(UnitId.Floor1, blocks).ShouldBe([R(10, 12)]);
        OccupancyCalculator.EffectiveOccupancy(UnitId.Floor2, blocks).ShouldBe([R(10, 12)]);
    }

    // ── Qayda 3: qardaşlar bir-birinə təsir etmir ─────────────────────────

    [Fact]
    public void Bir_mertebenin_tutulmasi_o_birini_baglamir()
    {
        CalendarBlock[] blocks = [Imported(UnitId.Floor2, R(10, 12))];

        OccupancyCalculator.EffectiveOccupancy(UnitId.Floor1, blocks)
            .ShouldBeEmpty("mərtəbələr fiziki olaraq ayrıdır");
    }

    [Fact]
    public void Her_iki_mertebe_ayri_tarixlerde_tutulanda_qardaslar_temiz_qalir()
    {
        CalendarBlock[] blocks =
        [
            Imported(UnitId.Floor1, R(5, 7)),
            Imported(UnitId.Floor2, R(20, 22)),
        ];

        OccupancyCalculator.EffectiveOccupancy(UnitId.Floor1, blocks).ShouldBe([R(5, 7)]);
        OccupancyCalculator.EffectiveOccupancy(UnitId.Floor2, blocks).ShouldBe([R(20, 22)]);

        OccupancyCalculator.EffectiveOccupancy(UnitId.WholeHouse, blocks)
            .ShouldBe([R(5, 7), R(20, 22)], "bütün ev hər iki mərtəbədən miras alır");
    }

    // ── Birləşdirmə ───────────────────────────────────────────────────────

    [Fact]
    public void Muxtelif_bolmelerin_ust_uste_dusen_bloklari_birlesir()
    {
        CalendarBlock[] blocks =
        [
            Imported(UnitId.Floor1, R(10, 15)),
            Imported(UnitId.Floor2, R(13, 20)),
        ];

        OccupancyCalculator.EffectiveOccupancy(UnitId.WholeHouse, blocks)
            .ShouldBe([R(10, 20)]);
    }

    [Fact]
    public void Eyni_gunu_orten_iki_platforma_bloku_tekrarlanmir()
    {
        // Normal haldır: eyni rezervasiya həm Airbnb, həm Booking feed-ində görünə bilər.
        CalendarBlock[] blocks =
        [
            Imported(UnitId.Floor1, R(10, 12), Channel.Airbnb),
            Imported(UnitId.Floor1, R(10, 12), Channel.Booking),
        ];

        OccupancyCalculator.EffectiveOccupancy(UnitId.Floor1, blocks).ShouldBe([R(10, 12)]);
    }

    [Fact]
    public void Manual_bloklar_da_doluluga_daxildir()
    {
        CalendarBlock[] blocks = [Manual(UnitId.Floor1, R(10, 12))];

        OccupancyCalculator.EffectiveOccupancy(UnitId.Floor1, blocks).ShouldBe([R(10, 12)]);
    }

    // ── IsAvailable ───────────────────────────────────────────────────────

    [Fact]
    public void Bos_araliq_satila_bilir()
    {
        CalendarBlock[] blocks = [Imported(UnitId.Floor1, R(10, 12))];

        OccupancyCalculator.IsAvailable(UnitId.Floor1, R(20, 25), blocks).ShouldBeTrue();
    }

    [Fact]
    public void Bir_gecesi_dolu_olan_araliq_satila_bilmir()
    {
        CalendarBlock[] blocks = [Imported(UnitId.Floor1, R(10, 12))];

        OccupancyCalculator.IsAvailable(UnitId.Floor1, R(11, 20), blocks)
            .ShouldBeFalse("11-i doludur");
    }

    [Fact]
    public void Cixis_gunu_eyni_gun_gelen_qonaga_satila_bilir()
    {
        // [10,12) bitir, [12,14) başlayır — 12-si boş deyil, sadəcə dəyişmə günüdür.
        CalendarBlock[] blocks = [Imported(UnitId.Floor1, R(10, 12))];

        OccupancyCalculator.IsAvailable(UnitId.Floor1, R(12, 14), blocks).ShouldBeTrue();
    }

    [Fact]
    public void Qardasin_tutulmasi_satisa_mane_olmur()
    {
        CalendarBlock[] blocks = [Imported(UnitId.Floor2, R(10, 12))];

        OccupancyCalculator.IsAvailable(UnitId.Floor1, R(10, 12), blocks).ShouldBeTrue();
        OccupancyCalculator.IsAvailable(UnitId.WholeHouse, R(10, 12), blocks).ShouldBeFalse();
    }

    // ── IsOccupiedOn ──────────────────────────────────────────────────────

    [Fact]
    public void Gun_yoxlamasi_yarıaciq_sərhədi_gozleyir()
    {
        CalendarBlock[] blocks = [Imported(UnitId.Floor1, R(10, 12))];

        OccupancyCalculator.IsOccupiedOn(UnitId.Floor1, new DateOnly(2027, 1, 11), blocks).ShouldBeTrue();
        OccupancyCalculator.IsOccupiedOn(UnitId.Floor1, new DateOnly(2027, 1, 12), blocks).ShouldBeFalse();
    }

    // ── Təsir önizləməsi ──────────────────────────────────────────────────

    [Fact]
    public void Mertebeni_bloklamaq_ozunu_ve_butun_evi_baglayir()
    {
        OccupancyCalculator.UnitsClosedByBlocking(UnitId.Floor1)
            .ShouldBe([UnitId.Floor1, UnitId.WholeHouse], ignoreOrder: true);
    }

    [Fact]
    public void Butun_evi_bloklamaq_her_uc_bolmeni_baglayir()
    {
        OccupancyCalculator.UnitsClosedByBlocking(UnitId.WholeHouse)
            .ShouldBe([UnitId.WholeHouse, UnitId.Floor1, UnitId.Floor2], ignoreOrder: true);
    }

    [Fact]
    public void Namelum_bolme_rədd_edilir()
    {
        Should.Throw<DomainException>(() => OccupancyCalculator.EffectiveOccupancy((UnitId)99, []));
    }
}
