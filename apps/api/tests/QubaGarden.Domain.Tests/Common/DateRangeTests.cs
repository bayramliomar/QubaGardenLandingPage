using QubaGarden.Domain.Common;
using Shouldly;
using Xunit;

namespace QubaGarden.Domain.Tests.Common;

public sealed class DateRangeTests
{
    private static DateOnly D(int day) => new(2027, 1, day);

    [Fact]
    public void Son_baslangicdan_evvel_ola_bilmez()
    {
        var act = () => { _ = new DateRange(D(10), D(5)); };
        Should.Throw<DomainException>(act);
    }

    [Fact]
    public void Bos_araliq_qebul_edilmir()
    {
        var act = () => { _ = new DateRange(D(10), D(10)); };
        Should.Throw<DomainException>(act);
    }

    [Fact]
    public void Gece_sayi_duzgun_hesablanir()
    {
        new DateRange(D(10), D(12)).Nights.ShouldBe(2);
    }

    [Theory]
    [InlineData(9, false)]
    [InlineData(10, true)]   // başlanğıc daxildir
    [InlineData(11, true)]
    [InlineData(12, false)]  // son daxil deyil
    public void Contains_yariaciq_araliqa_uygundur(int day, bool expected)
    {
        new DateRange(D(10), D(12)).Contains(D(day)).ShouldBe(expected);
    }

    [Fact]
    public void Toxunan_araliqlar_ust_uste_dusmur()
    {
        // Qonaq 12-də çıxır, başqası 12-də gəlir — eyni gün iki dəfə satıla bilər.
        var leaving = new DateRange(D(10), D(12));
        var arriving = new DateRange(D(12), D(14));

        leaving.Overlaps(arriving).ShouldBeFalse();
        arriving.Overlaps(leaving).ShouldBeFalse();
    }

    [Fact]
    public void Bir_gun_paylasan_araliqlar_ust_uste_dusur()
    {
        new DateRange(D(10), D(13)).Overlaps(new DateRange(D(12), D(15))).ShouldBeTrue();
    }

    [Fact]
    public void Tam_icinde_olan_araliq_ust_uste_dusur()
    {
        new DateRange(D(10), D(20)).Overlaps(new DateRange(D(12), D(14))).ShouldBeTrue();
    }

    [Fact]
    public void Ayri_araliqlar_ust_uste_dusmur()
    {
        new DateRange(D(1), D(5)).Overlaps(new DateRange(D(10), D(15))).ShouldBeFalse();
    }

    [Fact]
    public void Bitisik_araliqlar_taninir()
    {
        new DateRange(D(1), D(5)).IsAdjacentTo(new DateRange(D(5), D(9))).ShouldBeTrue();
        new DateRange(D(5), D(9)).IsAdjacentTo(new DateRange(D(1), D(5))).ShouldBeTrue();
        new DateRange(D(1), D(5)).IsAdjacentTo(new DateRange(D(6), D(9))).ShouldBeFalse();
    }

    [Fact]
    public void Bitisik_araliqlar_birlesir()
    {
        new DateRange(D(1), D(5)).Merge(new DateRange(D(5), D(9)))
            .ShouldBe(new DateRange(D(1), D(9)));
    }

    [Fact]
    public void Ust_uste_dusen_araliqlar_birlesir()
    {
        new DateRange(D(1), D(7)).Merge(new DateRange(D(5), D(9)))
            .ShouldBe(new DateRange(D(1), D(9)));
    }

    [Fact]
    public void Ayri_araliqlar_birlesdirile_bilmez()
    {
        var act = () => { _ = new DateRange(D(1), D(5)).Merge(new DateRange(D(10), D(15))); };
        Should.Throw<DomainException>(act);
    }

    [Fact]
    public void Siralama_baslangica_sonra_sona_gore_olur()
    {
        List<DateRange> ranges =
        [
            new(D(10), D(12)),
            new(D(1), D(20)),
            new(D(1), D(5)),
        ];

        ranges.Sort();

        ranges.ShouldBe([
            new DateRange(D(1), D(5)),
            new DateRange(D(1), D(20)),
            new DateRange(D(10), D(12)),
        ]);
    }

    [Fact]
    public void Eyni_deyerli_araliqlar_beraberdir()
    {
        new DateRange(D(1), D(5)).ShouldBe(new DateRange(D(1), D(5)));
    }
}
