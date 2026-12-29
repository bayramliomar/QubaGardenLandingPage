using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Bookings;

namespace QubaGarden.Application.Bookings;

/// <summary>Rezervasiya olmayan istəklərin ad və telefonunu 30 gündən sonra silir.</summary>
public sealed class ForgetBookings(IBookingStore store, TimeProvider timeProvider)
{
    public Task ExecuteAsync(CancellationToken cancellationToken = default) =>
        store.DeleteUnconfirmedAsync(timeProvider.GetUtcNow() - Booking.UnconfirmedLifetime, cancellationToken);
}
