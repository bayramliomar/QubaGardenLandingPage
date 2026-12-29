using System.Globalization;
using System.Text;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Chat;
using QubaGarden.Domain.Bookings;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Bookings;

/// <summary>Söhbətin rezervasiyaya aid hissəsi: qiymət və endirim. Qurulmayanda Qubi qiymət demir.</summary>
public sealed class ChatBooking(PriceStay priceStay, AskDiscount askDiscount, IDiscountStore discounts)
{
    /// <summary>Boş hissələrə qiymət yazır. Uzun qalma sahibkarla danışılır, ona görə qiyməti yoxdur.</summary>
    public async Task<Stay> PriceAsync(Stay stay, Guid conversationId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(stay);

        var range = new DateRange(stay.CheckIn, stay.CheckOut);
        if (range.Nights > Booking.MaxNights || !stay.Units.Any(unit => unit.IsFree))
        {
            return stay;
        }

        var prices = await priceStay.ExecuteAsync(range, conversationId, cancellationToken).ConfigureAwait(false);
        return stay with { Units = [.. stay.Units.Select(unit => unit.IsFree ? unit with { Price = prices[unit.Unit] } : unit)] };
    }

    /// <param name="stay">Bu cavabda yoxlanmış günlər: qiyməti deyilməyən günlərə endirim istənilmir.</param>
    public Task<string> AskAsync(Guid conversationId, Stay? stay, DiscountWish wish, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(wish);

        return stay?.Units.FirstOrDefault(unit => unit.Unit == wish.Unit) is { Price: not null }
            ? askDiscount.ExecuteAsync(conversationId, wish.Unit, new DateRange(stay.CheckIn, stay.CheckOut), wish.Total, cancellationToken)
            : Task.FromResult("Call check_stay for the days first. A discount can be asked only for a free part of the house that has a price.");
    }

    /// <summary>Bu söhbətin endirim istəkləri — qaydaların sonuna.</summary>
    public async Task<string> DescribeDiscountsAsync(Guid conversationId, CancellationToken cancellationToken)
    {
        var text = new StringBuilder();

        foreach (var request in await discounts.GetAsync(conversationId, cancellationToken).ConfigureAwait(false))
        {
            text.Append(CultureInfo.InvariantCulture, $"Discount asked for {request.Unit}, {request.Range.Start:yyyy-MM-dd} to {request.Range.End:yyyy-MM-dd}: ")
                .AppendLine(request.IsAccepted switch
                {
                    true => $"the owner agreed to {request.WantedTotal} AZN in total. Call check_stay for these days so that the card shows it.",
                    false => $"the owner refused. The price stays {request.Total} AZN.",
                    null => "the owner has not answered yet.",
                });
        }

        return text.ToString();
    }
}
