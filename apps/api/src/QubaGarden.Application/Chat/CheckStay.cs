using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Alerts;
using QubaGarden.Application.Availability;
using QubaGarden.Application.Bookings;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Chat;

/// <summary>Qonağın istədiyi günlər, modelin yazdığı kimi — hələ yoxlanılmayıb.</summary>
public sealed record StayDates(string? CheckIn, string? CheckOut);

/// <param name="Problem">Günlər yoxlanıla bilmədi; səbəb model üçündür.</param>
public sealed record StayAnswer(Stay? Stay, string? Problem);

/// <param name="Units">Hər üç bölmə, təqvimdən olduğu kimi.</param>
public sealed record Stay(DateOnly CheckIn, DateOnly CheckOut, IReadOnlyList<StayUnit> Units);

/// <param name="Occupied">Bu günlərin yaxınlığındakı dolu gecələr.</param>
/// <param name="Price">Rezervasiya qurulmayıbsa və ya bölmə boş deyilsə <c>null</c>.</param>
public sealed record StayUnit(UnitId Unit, bool IsFree, IReadOnlyList<DateRange> Occupied, StayPrice? Price = null);

/// <summary>Günlərin boş olub-olmadığını real təqvimdən deyir. Bunu dil modeli yox, bu sinif həll edir.</summary>
public sealed class CheckStay(GetAvailability availability, IChannelListingReader listings, IBookingStore bookings, TimeProvider timeProvider)
{
    public const int MaxNights = 60;

    private const int MaxDaysAhead = 700;

    /// <summary>Dolu günlərə yaxın boş gün təklif etmək üçün.</summary>
    private const int DaysAround = 14;

    public async Task<StayAnswer> ExecuteAsync(StayDates dates, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dates);

        var now = timeProvider.GetUtcNow();
        var today = BakuTime.DayOf(now);

        if (!TryParse(dates.CheckIn, out var checkIn) || !TryParse(dates.CheckOut, out var checkOut))
        {
            return Problem("Dates must be real days written as YYYY-MM-DD.");
        }

        if (checkIn < today || checkOut <= checkIn)
        {
            return Problem($"Check-in cannot be before today ({today:yyyy-MM-dd}) and check-out must be after check-in.");
        }

        if (checkOut.DayNumber - checkIn.DayNumber > MaxNights || checkOut.DayNumber - today.DayNumber > MaxDaysAhead)
        {
            return Problem($"At most {MaxNights} nights and {MaxDaysAhead} days ahead can be checked.");
        }

        // Köhnə təqvimlə "boşdur" demək ikiqat rezervasiya riskidir.
        var active = await listings.GetActiveAsync(cancellationToken).ConfigureAwait(false);
        if (active.Any(listing => !(now - listing.LastSyncedAt <= FindAlerts.StaleAfter)))
        {
            return Problem("The calendar is not up to date right now, so free days cannot be confirmed. Send the guest to WhatsApp.");
        }

        var stay = new DateRange(checkIn, checkOut);
        var start = checkIn.AddDays(-DaysAround);
        var window = new DateRange(start < today ? today : start, checkOut.AddDays(DaysAround));
        var units = await availability.ForAllUnitsAsync(window, cancellationToken).ConfigureAwait(false);

        // Başqa qonağın beh göndərməsi gözlənilən günlər. Vaxtı bitəndə özü boşalır.
        var waiting = await bookings.GetWaitingAsync(stay, now, cancellationToken).ConfigureAwait(false);

        return new StayAnswer(
            new Stay(checkIn, checkOut, [.. units.Select(unit => new StayUnit(
                unit.Unit,
                !unit.OccupiedRanges.Any(range => range.Overlaps(stay)) && !waiting.Any(booking => booking.Conflicts(unit.Unit, stay)),
                unit.OccupiedRanges))]),
            Problem: null);
    }

    private static bool TryParse(string? text, out DateOnly day) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", out day);

    private static StayAnswer Problem(string text) => new(Stay: null, text);
}
