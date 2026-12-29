using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Alerts;
using QubaGarden.Domain.Bookings;

namespace QubaGarden.Application.Bookings;

/// <param name="Total">Rezervasiyaların tam məbləği, manatla: beh və qalıq birlikdə.</param>
public sealed record Income(int Total, int Count);

/// <param name="Coming">Hələ bitməmiş, yaxından uzağa.</param>
/// <param name="Past">Bitmiş, sonuncudan əvvəlkinə.</param>
public sealed record BookingOverview(
    IReadOnlyList<Booking> Coming, IReadOnlyList<Booking> Past, Income Today, Income Week, Income Month, Income All);

/// <summary>Təsdiqlənmiş rezervasiyalar və gəlir. Panel və bot eyni rəqəmi buradan alır.</summary>
public sealed class GetBookings(IBookingStore bookings, TimeProvider timeProvider)
{
    public async Task<BookingOverview> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var today = BakuTime.DayOf(timeProvider.GetUtcNow());
        var confirmed = await bookings.GetConfirmedAsync(cancellationToken).ConfigureAwait(false);

        return new BookingOverview(
            [.. confirmed.Where(booking => booking.Range.End >= today).OrderBy(booking => booking.Range.Start)],
            [.. confirmed.Where(booking => booking.Range.End < today).OrderByDescending(booking => booking.Range.Start)],
            Since(today),
            Since(NightPrices.MondayOf(today)),
            Since(new DateOnly(today.Year, today.Month, 1)),
            Since(DateOnly.MinValue));

        // Qonağın gəldiyi günə görə yox, sahibkarın təsdiq etdiyi günə görə.
        Income Since(DateOnly day)
        {
            var counted = confirmed.Where(booking => BakuTime.DayOf(booking.ConfirmedAt!.Value) >= day).ToList();
            return new Income(counted.Sum(booking => booking.Total), counted.Count);
        }
    }
}
