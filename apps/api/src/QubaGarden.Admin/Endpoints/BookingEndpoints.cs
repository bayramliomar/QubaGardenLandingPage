using QubaGarden.Application.Bookings;
using QubaGarden.Domain.Bookings;

namespace QubaGarden.Admin.Endpoints;

/// <summary>Qubi ilə gələn rezervasiyalar və gəlir. Yalnız oxuyur: təsdiq Telegram-dadır.</summary>
internal static class BookingEndpoints
{
    public static void MapBookings(this RouteGroupBuilder api) =>
        api.MapGet("/bookings", async (GetBookings bookings, CancellationToken cancellationToken) =>
        {
            var overview = await bookings.ExecuteAsync(cancellationToken).ConfigureAwait(false);

            return Results.Ok(new
            {
                Coming = overview.Coming.Select(Describe),
                Past = overview.Past.Select(Describe),
                Income = new { overview.Today, overview.Week, overview.Month, overview.All },
            });
        });

    private static object Describe(Booking booking) => new
    {
        booking.Number,
        booking.Unit,
        booking.Range.Start,
        booking.Range.End,
        booking.Guests,
        booking.Name,
        booking.Phone,
        booking.Total,
        Paid = Booking.Deposit,
        Remaining = booking.Total - Booking.Deposit,
        booking.ConfirmedAt,
    };
}
