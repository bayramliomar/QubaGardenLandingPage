using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Bookings;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Bookings;

/// <summary>Endirim istəyini sahibkara çatdırır. Mesajı bot göndərir.</summary>
public sealed class AskDiscount(PriceStay priceStay, IDiscountStore store, TimeProvider timeProvider)
{
    /// <returns>Model üçün cavab. Endirimi heç vaxt özü qəbul etmir.</returns>
    public async Task<string> ExecuteAsync(
        Guid conversationId, UnitId unit, DateRange stay, int wantedTotal, CancellationToken cancellationToken = default)
    {
        var asked = await store.GetAsync(conversationId, cancellationToken).ConfigureAwait(false);

        if (asked.LastOrDefault(request => request.Unit == unit && request.Range == stay) is { IsAccepted: not true } last)
        {
            return last.IsAccepted is null
                ? "The owner has already been asked about these days and has not answered yet."
                : "The owner has already refused a discount for these days. The price stays.";
        }

        if (asked.Count >= DiscountRequest.MaxPerConversation)
        {
            return "No more discounts can be asked for in this chat. The price stays.";
        }

        var price = (await priceStay.ExecuteAsync(stay, conversationId, cancellationToken).ConfigureAwait(false))[unit];

        try
        {
            store.Add(DiscountRequest.Ask(conversationId, unit, stay, price.Total, wantedTotal, timeProvider.GetUtcNow()));
        }
        catch (DomainException)
        {
            return "The owner was not asked: this total is not possible. The price stays.";
        }

        await store.SaveAsync(cancellationToken).ConfigureAwait(false);
        return "The owner has been asked and has not answered yet. The guest can write here again in a few minutes to learn the answer.";
    }
}
