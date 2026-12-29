using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Chat;
using QubaGarden.Domain.Bookings;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Bookings;

/// <param name="ExpectedTotal">Qonağın gördüyü qiymət.</param>
public sealed record BookingWish(
    Guid? ConversationId, DateOnly CheckIn, DateOnly CheckOut, UnitId Unit, int Guests, string? Name, string? Phone, int ExpectedTotal);

public enum BookingOutcome
{
    Made,
    Invalid,
    /// <summary>Günlər bu arada tutulub və ya təqvim köhnədir.</summary>
    Taken,
    /// <summary>Qiymət qonaq kartı görəndən sonra dəyişib.</summary>
    PriceChanged,
    LimitReached,
}

/// <summary>Son 24 saatın istək sayı. Yaddaşdadır: qonağın internet ünvanı bazaya yazılmır.</summary>
public sealed class BookingLimits(TimeProvider timeProvider)
{
    /// <summary>Hər istək günləri 15 dəqiqə saxlayır: bir nəfər evi boş yerə bağlı saxlaya bilməsin.</summary>
    public const int PerVisitor = 3;

    /// <summary>Ünvanı saxtalaşdırmaq olar, ona görə ümumi hədd də var.</summary>
    public const int PerDay = 30;

    private readonly Lock _lock = new();
    private readonly List<(string? Address, DateTimeOffset At)> _taken = [];

    public bool TryTake(string? address)
    {
        var now = timeProvider.GetUtcNow();

        lock (_lock)
        {
            _taken.RemoveAll(item => item.At <= now - TimeSpan.FromDays(1));

            if (_taken.Count >= PerDay || _taken.Count(item => item.Address == address) >= PerVisitor)
            {
                return false;
            }

            _taken.Add((address, now));
            return true;
        }
    }
}

/// <summary>Günləri qonaq üçün 15 dəqiqə saxlayır. Təqvimi dəyişmir: bunu yalnız sahibkarın təsdiqi edir.</summary>
public sealed class MakeBooking(
    IBookingStore store, IBlockReader blocks, CheckStay checkStay, PriceStay priceStay, BookingLimits limits, TimeProvider timeProvider)
{
    public async Task<(BookingOutcome Outcome, Booking? Booking)> ExecuteAsync(
        BookingWish wish, string? address, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(wish);

        if (wish.CheckOut <= wish.CheckIn || !Enum.IsDefined(wish.Unit))
        {
            return (BookingOutcome.Invalid, null);
        }

        var range = new DateRange(wish.CheckIn, wish.CheckOut);

        return await store.InTurnAsync<(BookingOutcome, Booking?)>(async () =>
        {
            var answer = await checkStay.ExecuteAsync(new StayDates($"{wish.CheckIn:O}", $"{wish.CheckOut:O}"), cancellationToken).ConfigureAwait(false);
            // Paneldə indicə bağlanan gün saytda hələ görünmür, amma satıla bilməz.
            var taken = await blocks.GetBlocksAsync(UnitHierarchy.OccupancySources(wish.Unit), range, cancellationToken).ConfigureAwait(false);
            if (taken.Count > 0 || answer.Stay?.Units.Single(unit => unit.Unit == wish.Unit).IsFree != true)
            {
                return (BookingOutcome.Taken, null);
            }

            var price = (await priceStay.ExecuteAsync(range, wish.ConversationId, cancellationToken).ConfigureAwait(false))[wish.Unit];
            if (price.Total != wish.ExpectedTotal)
            {
                return (BookingOutcome.PriceChanged, null);
            }

            Booking booking;
            try
            {
                booking = Booking.Request(wish.Unit, range, wish.Guests, wish.Name, wish.Phone, price.Total, timeProvider.GetUtcNow());
            }
            catch (DomainException)
            {
                return (BookingOutcome.Invalid, null);
            }

            if (!limits.TryTake(address))
            {
                return (BookingOutcome.LimitReached, null);
            }

            store.Add(booking);
            await store.SaveAsync(cancellationToken).ConfigureAwait(false);
            return (BookingOutcome.Made, booking);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Qonaq "Göndərdim" basdı: bot sahibkara xəbər verir.</summary>
    /// <returns><c>null</c> — belə istək yoxdur.</returns>
    public async Task<Booking?> SayPaidAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var booking = await store.FindAsync(id, cancellationToken).ConfigureAwait(false);

        if (booking?.StatusAt(timeProvider.GetUtcNow()) == BookingStatus.Waiting)
        {
            booking.SayPaid(timeProvider.GetUtcNow());
            await store.SaveAsync(cancellationToken).ConfigureAwait(false);
        }

        return booking;
    }
}
