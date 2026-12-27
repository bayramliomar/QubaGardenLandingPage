using QubaGarden.Application.Partnership;

namespace QubaGarden.Application.Abstractions;

/// <summary>Əməkdaşlıq təklifini sahibkara çatdırır. Kimə getdiyini yalnız bu sinif bilir.</summary>
public interface IOfferMail
{
    /// <exception cref="OfferMailException">Məktub getmədi.</exception>
    Task SendAsync(Offer offer, CancellationToken cancellationToken);
}

/// <summary>Mətnində ünvan və məktubun özü olmur: bu xəta log-a yazılır.</summary>
public sealed class OfferMailException : Exception
{
    public OfferMailException()
    {
    }

    public OfferMailException(string message)
        : base(message)
    {
    }

    public OfferMailException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
