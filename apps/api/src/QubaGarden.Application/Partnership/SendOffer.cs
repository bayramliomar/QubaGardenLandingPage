using QubaGarden.Application.Abstractions;

namespace QubaGarden.Application.Partnership;

public enum OfferOutcome
{
    Sent,
    /// <summary>Nəsə yazılmayıb və ya səhvdir.</summary>
    Invalid,
    LimitReached,
}

/// <summary>Əməkdaşlıq təklifini yoxlayıb sahibkarın mailinə göndərir. Heç nə saxlamır.</summary>
public sealed class SendOffer(IOfferMail mail, OfferLimits limits)
{
    /// <param name="address">Göndərənin internet ünvanı.</param>
    public async Task<OfferOutcome> ExecuteAsync(Offer? offer, string? address, CancellationToken cancellationToken = default)
    {
        if (offer is null)
        {
            return OfferOutcome.Invalid;
        }

        if (!limits.TryTake(address))
        {
            return OfferOutcome.LimitReached;
        }

        await mail.SendAsync(offer, cancellationToken).ConfigureAwait(false);
        return OfferOutcome.Sent;
    }
}
