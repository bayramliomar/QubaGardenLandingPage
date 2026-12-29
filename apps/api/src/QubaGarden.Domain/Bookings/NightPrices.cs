using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Domain.Bookings;

/// <summary>Bir mərtəbənin gecə qiyməti, manatla. Eyni günlərə hamıya eyni qiymət deyilir: yalnız təqvimdən asılıdır.</summary>
public static class NightPrices
{
    public const int Quiet = 120;
    public const int Busy = 130;
    public const int BusyHoliday = 140;

    /// <summary>Bazar ertəsindən bazara qədər 7 gecədən bu qədəri doludursa, həftə sıx sayılır.</summary>
    public const int BusyWeekNights = 3;

    /// <param name="occupied">Mərtəbənin dolu günləri. Qalmanın ilk və son həftəsini tam əhatə etməlidir.</param>
    public static int Of(DateOnly night, IReadOnlyCollection<DateRange> occupied, IReadOnlySet<DateOnly> holidays)
    {
        ArgumentNullException.ThrowIfNull(occupied);
        ArgumentNullException.ThrowIfNull(holidays);

        var monday = MondayOf(night);
        var isBusy = Enumerable.Range(0, 7).Count(day => occupied.Any(range => range.Contains(monday.AddDays(day)))) >= BusyWeekNights;

        return IsHoliday(night, holidays) ? (isBusy ? BusyHoliday : Busy)
            : isBusy || night.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? Busy
            : Quiet;
    }

    /// <summary>Qalmanın bütün gecələri. Bütün ev iki mərtəbənin cəmidir.</summary>
    /// <param name="occupied">Hər mərtəbənin dolu günləri.</param>
    public static IReadOnlyList<int> Of(
        UnitId unit, DateRange stay, IReadOnlyDictionary<UnitId, IReadOnlyList<DateRange>> occupied, IReadOnlySet<DateOnly> holidays)
    {
        ArgumentNullException.ThrowIfNull(occupied);

        UnitId[] floors = unit == UnitId.WholeHouse ? [UnitId.Floor1, UnitId.Floor2] : [unit];
        return [.. Enumerable.Range(0, stay.Nights).Select(night => floors.Sum(floor => Of(stay.Start.AddDays(night), occupied[floor], holidays)))];
    }

    public static DateOnly MondayOf(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    /// <summary>Yeni il və Novruz hər il eyni gündədir. Ramazan və Qurban ayardan gəlir.</summary>
    private static bool IsHoliday(DateOnly day, IReadOnlySet<DateOnly> holidays) =>
        day is { Month: 12, Day: 31 } or { Month: 1, Day: <= 2 } or { Month: 3, Day: >= 20 and <= 24 } || holidays.Contains(day);
}
