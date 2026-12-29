using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Domain.Bookings;

/// <summary>Qonağın istədiyi endirim. Qərarı yalnız sahibkar verir, Qubi yox.</summary>
public sealed class DiscountRequest
{
    /// <summary>Bir söhbətdə. Sahibkarın telefonu hər cümlədə səslənməsin.</summary>
    public const int MaxPerConversation = 2;

    private DiscountRequest()
    {
    }

    public Guid Id { get; private set; }

    /// <summary>Sahibkar üçün qısa nömrə. Baza verir.</summary>
    public int Number { get; private set; }

    public Guid ConversationId { get; private set; }

    public UnitId Unit { get; private set; }

    public DateRange Range { get; private set; }

    /// <summary>Adi qiymət, bütün gecələr üçün.</summary>
    public int Total { get; private set; }

    /// <summary>Qonağın istədiyi, bütün gecələr üçün.</summary>
    public int WantedTotal { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary><c>null</c> — sahibkar hələ cavab verməyib.</summary>
    public bool? IsAccepted { get; private set; }

    /// <exception cref="DomainException">Məbləğ endirim deyil və ya yarıdan azdır.</exception>
    public static DiscountRequest Ask(Guid conversationId, UnitId unit, DateRange range, int total, int wantedTotal, DateTimeOffset now)
    {
        if (wantedTotal >= total || wantedTotal * 2 < total)
        {
            throw new DomainException("Məbləğ adi qiymətdən az, yarısından çox olmalıdır.");
        }

        return new DiscountRequest
        {
            Id = Guid.CreateVersion7(now),
            ConversationId = conversationId,
            Unit = unit,
            Range = range,
            Total = total,
            WantedTotal = wantedTotal,
            CreatedAt = now,
        };
    }

    /// <returns><c>false</c> — cavab əvvəl verilib və dəyişmir: qonaq onu görmüş ola bilər.</returns>
    public bool Answer(bool isAccepted)
    {
        if (IsAccepted is not null)
        {
            return false;
        }

        IsAccepted = isAccepted;
        return true;
    }
}
