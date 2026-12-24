using QubaGarden.Domain.Common;
using Shouldly;
using Xunit;

namespace QubaGarden.Domain.Tests.Common;

public sealed class DateRangesTests
{
    private static DateRange R(int start, int end) =>
        new(new DateOnly(2027, 1, start), new DateOnly(2027, 1, end));

    [Fact]
    public void Bos_siyahi_bos_qalir()
    {
        DateRanges.Normalize([]).ShouldBeEmpty();
    }

    [Fact]
    public void Araliqlar_siralanir()
    {
        DateRanges.Normalize([R(20, 22), R(5, 7), R(12, 14)])
            .ShouldBe([R(5, 7), R(12, 14), R(20, 22)]);
    }

    [Fact]
    public void Ust_uste_dusen_araliqlar_birlesir()
    {
        DateRanges.Normalize([R(10, 15), R(12, 20)]).ShouldBe([R(10, 20)]);
    }

    [Fact]
    public void Tam_ehate_olunan_araliq_udulur()
    {
        DateRanges.Normalize([R(10, 20), R(12, 14)]).ShouldBe([R(10, 20)]);
    }

    [Fact]
    public void Bitisik_araliqlar_birlesir()
    {
        // [10,12) və [12,14) arasında boş gün yoxdur.
        DateRanges.Normalize([R(10, 12), R(12, 14)]).ShouldBe([R(10, 14)]);
    }

    [Fact]
    public void Arasinda_bosluq_olan_araliqlar_ayri_qalir()
    {
        // [10,12) və [13,15) — 12-si boşdur, birləşdirmək onu itirərdi.
        DateRanges.Normalize([R(10, 12), R(13, 15)]).ShouldBe([R(10, 12), R(13, 15)]);
    }

    [Fact]
    public void Eyni_araliq_tekrarlanirsa_bir_defe_qalir()
    {
        DateRanges.Normalize([R(10, 12), R(10, 12), R(10, 12)]).ShouldBe([R(10, 12)]);
    }

    [Fact]
    public void Zencirvari_ust_uste_dusme_tam_birlesir()
    {
        DateRanges.Normalize([R(1, 5), R(4, 9), R(8, 12)]).ShouldBe([R(1, 12)]);
    }

    [Fact]
    public void Sira_neticeye_tesir_etmir()
    {
        DateRange[] ranges = [R(8, 12), R(1, 5), R(4, 9)];
        var forward = DateRanges.Normalize(ranges);
        var backward = DateRanges.Normalize(ranges.Reverse());

        backward.ShouldBe(forward);
    }

    [Fact]
    public void Covers_yarıaciq_sərhədi_gozleyir()
    {
        DateRange[] ranges = [R(10, 12)];

        DateRanges.Covers(ranges, new DateOnly(2027, 1, 10)).ShouldBeTrue();
        DateRanges.Covers(ranges, new DateOnly(2027, 1, 11)).ShouldBeTrue();
        DateRanges.Covers(ranges, new DateOnly(2027, 1, 12)).ShouldBeFalse("son gün daxil deyil");
        DateRanges.Covers(ranges, new DateOnly(2027, 1, 9)).ShouldBeFalse();
    }

    [Fact]
    public void OverlapsAny_bir_gece_ortulse_bele_true_qaytarir()
    {
        DateRange[] ranges = [R(10, 20)];

        DateRanges.OverlapsAny(ranges, R(19, 25)).ShouldBeTrue();
        DateRanges.OverlapsAny(ranges, R(20, 25)).ShouldBeFalse("toxunan aralıqlar üst-üstə düşmür");
        DateRanges.OverlapsAny(ranges, R(5, 10)).ShouldBeFalse();
    }

    [Fact]
    public void Subtract_yalniz_ortulmeyen_hisseleri_qaytarir()
    {
        static DateOnly Day(int day) => new(2027, 3, day);
        var range = new DateRange(Day(5), Day(15));

        DateRanges.Subtract(range, []).ShouldBe([range]);
        DateRanges.Subtract(range, [new DateRange(Day(1), Day(20))]).ShouldBeEmpty();
        DateRanges.Subtract(range, [new DateRange(Day(1), Day(6)), new DateRange(Day(9), Day(11)), new DateRange(Day(15), Day(18))])
            .ShouldBe([new DateRange(Day(6), Day(9)), new DateRange(Day(11), Day(15))]);
    }
}
