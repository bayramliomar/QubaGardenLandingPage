using QubaGarden.Domain.Common;

namespace QubaGarden.Domain.Calendar;

/// <summary>
/// Feed-dən oxunmuş bir hadisə — hələ blok deyil.
/// </summary>
/// <param name="Uid">iCal <c>VEVENT UID</c>. Eyni rezervasiya hər çəkilişdə eyni UID ilə gəlir.</param>
/// <param name="Range">Tutulmuş aralıq.</param>
/// <remarks>
/// Parse nəticəsinin daşıyıcısıdır. Parse-ın özü <c>Infrastructure</c> qatındadır —
/// <c>Domain</c> nə HTTP, nə iCal kitabxanası tanıyır.
/// </remarks>
public sealed record ImportedEvent(string Uid, DateRange Range)
{
    /// <summary>Boş və ya yalnız boşluqdan ibarət UID qəbul edilmir.</summary>
    public string Uid { get; } = string.IsNullOrWhiteSpace(Uid)
        ? throw new DomainException("Feed hadisəsinin UID-i boş ola bilməz — təkrar idxalı ayırd etmək mümkün olmaz.")
        : Uid.Trim();
}
