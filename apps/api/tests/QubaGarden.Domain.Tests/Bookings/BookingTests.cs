using QubaGarden.Domain.Bookings;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;
using Shouldly;

namespace QubaGarden.Domain.Tests.Bookings;

/// <summary>Sahibkarın qiymət və beh qaydaları.</summary>
public sealed class BookingTests
{
    private static readonly DateTimeOffset Now = new(2027, 2, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly IReadOnlySet<DateOnly> Holidays = new HashSet<DateOnly> { new(2027, 3, 10) };

    private static DateOnly Day(int month, int day) => new(2027, month, day);

    private static DateRange Nights(int start, int count) => new(Day(2, start), Day(2, start).AddDays(count));

    [Theory]
    // 8 fevral 2027 bazar ertəsidir.
    [InlineData(2, 9, 0, 120)]
    [InlineData(2, 9, 2, 120)]
    [InlineData(2, 9, 3, 130)]
    [InlineData(2, 12, 0, 120)] // cümə
    [InlineData(2, 13, 0, 130)] // şənbə
    [InlineData(2, 14, 0, 130)] // bazar
    [InlineData(2, 14, 3, 130)]
    [InlineData(3, 10, 0, 130)] // ayardakı bayram
    [InlineData(3, 10, 3, 140)]
    [InlineData(3, 22, 0, 130)] // Novruz
    [InlineData(1, 1, 3, 140)] // Yeni il
    public void Gecenin_qiymeti_hefteden_ve_bayramdan_asilidir(int month, int day, int filled, int price)
    {
        var night = Day(month, day);
        DateRange[] occupied = filled == 0 ? [] : [new(NightPrices.MondayOf(night), NightPrices.MondayOf(night).AddDays(filled))];

        NightPrices.Of(night, occupied, Holidays).ShouldBe(price);
    }

    [Fact]
    public void Basqa_heftenin_dolulugu_ve_basqa_mertebe_qiymeti_deyismir()
    {
        var occupied = new Dictionary<UnitId, IReadOnlyList<DateRange>>
        {
            [UnitId.Floor1] = [Nights(1, 7)],
            [UnitId.Floor2] = [Nights(8, 3)],
        };

        // Cümədən bazar ertəsinə: cümə, şənbə, bazar.
        NightPrices.Of(UnitId.Floor1, Nights(12, 3), occupied, Holidays).ShouldBe([120, 130, 130]);
        NightPrices.Of(UnitId.Floor2, Nights(12, 3), occupied, Holidays).ShouldBe([130, 130, 130]);
        NightPrices.Of(UnitId.WholeHouse, Nights(12, 3), occupied, Holidays).ShouldBe([250, 260, 260]);
    }

    [Theory]
    [InlineData("050 123 45 67", "+994501234567")]
    [InlineData("+994 (50) 123-45-67", "+994501234567")]
    [InlineData("994501234567", "+994501234567")]
    [InlineData("0044 20 7946 0958", "+442079460958")]
    [InlineData("+7 900 123 45 67", "+79001234567")]
    [InlineData("12345", null)]
    [InlineData("050 123 45 6", null)]
    [InlineData("wa.me/994501234567", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Telefon_bir_sekilde_saxlanilir(string? typed, string? phone) => PhoneNumber.Parse(typed).ShouldBe(phone);

    [Theory]
    [InlineData(UnitId.Floor1, 7, "Aysel", 2)]
    [InlineData(UnitId.Floor2, 0, "Aysel", 2)]
    [InlineData(UnitId.Floor2, 8, "A", 2)]
    [InlineData(UnitId.Floor2, 8, "\u200B\u200B\u200B", 2)]
    [InlineData(UnitId.Floor2, 8, "Aysel", 8)]
    public void Yanlis_istek_qebul_edilmir(UnitId unit, int guests, string name, int nights) =>
        Should.Throw<DomainException>(() => Booking.Request(unit, Nights(9, nights), guests, name, "0501234567", 240, Now));

    [Fact]
    public void Gunler_15_deqiqe_saxlanilir_ve_ad_bir_setirdir()
    {
        var booking = Booking.Request(UnitId.Floor2, Nights(9, 2), 8, " Aysel\n/beh_1002 ", "0501234567", 240, Now);

        booking.Name.ShouldBe("Aysel /beh_1002");
        booking.StatusAt(Now.AddMinutes(15).AddSeconds(-1)).ShouldBe(BookingStatus.Waiting);
        booking.StatusAt(Now.AddMinutes(15)).ShouldBe(BookingStatus.Expired);
        booking.Conflicts(UnitId.WholeHouse, Nights(10, 1)).ShouldBeTrue();
        booking.Conflicts(UnitId.Floor1, Nights(10, 1)).ShouldBeFalse();
        booking.Conflicts(UnitId.Floor2, Nights(11, 1)).ShouldBeFalse();
    }

    [Fact]
    public void Endirimin_cavabi_bir_defe_verilir_ve_yarisindan_az_istenilmir()
    {
        var request = DiscountRequest.Ask(Guid.NewGuid(), UnitId.Floor1, Nights(9, 2), 260, 250, Now);

        request.Answer(isAccepted: false).ShouldBeTrue();
        request.Answer(isAccepted: true).ShouldBeFalse();
        request.IsAccepted.ShouldBe(false);
        Should.Throw<DomainException>(() => DiscountRequest.Ask(Guid.NewGuid(), UnitId.Floor1, Nights(9, 2), 260, 260, Now));
        Should.Throw<DomainException>(() => DiscountRequest.Ask(Guid.NewGuid(), UnitId.Floor1, Nights(9, 2), 260, 100, Now));
    }
}
