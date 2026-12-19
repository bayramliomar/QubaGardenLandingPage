namespace QubaGarden.Domain.Channels;

/// <summary>
/// Rezervasiya kanalları. Dəyərlər DB-də saxlanılır — <b>heç vaxt dəyişdirilməməlidir</b>.
/// </summary>
public enum Channel
{
    Airbnb = 1,
    Booking = 2,
    Vrbo = 3,

    /// <summary>Telefon, WhatsApp və ya admin paneldən birbaşa.</summary>
    Direct = 4,
}
