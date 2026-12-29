using QubaGarden.Domain.Chat;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Domain.Bookings;

public enum BookingStatus
{
    /// <summary>Günlər qonaq üçün saxlanılır, beh gözlənilir.</summary>
    Waiting,
    /// <summary>Beh vaxtında təsdiqlənmədi, günlər boşdur. Sahibkar nömrə ilə yenə təsdiqləyə bilər.</summary>
    Expired,
    Confirmed,
}

/// <summary>Saytdan gələn rezervasiya istəyi. Sahibkar behi təsdiqləyəndə rezervasiya olur.</summary>
public sealed class Booking
{
    public static readonly TimeSpan HoldTime = TimeSpan.FromMinutes(15);

    /// <summary>Təsdiqlənməmiş istəyin adı və telefonu bundan sonra silinir.</summary>
    public static readonly TimeSpan UnconfirmedLifetime = TimeSpan.FromDays(30);

    /// <summary>Manatla.</summary>
    public const int Deposit = 50;

    /// <summary>Uzun qalma sahibkarla danışılır.</summary>
    public const int MaxNights = 7;

    public const int MaxNameLength = 60;

    private Booking()
    {
        Name = string.Empty;
        Phone = string.Empty;
    }

    /// <summary>Təsadüfi nömrə: onu yalnız qonağın brauzeri bilir.</summary>
    public Guid Id { get; private set; }

    /// <summary>Sahibkar və qonaq üçün qısa nömrə. Baza verir.</summary>
    public int Number { get; private set; }

    public UnitId Unit { get; private set; }

    public DateRange Range { get; private set; }

    public int Guests { get; private set; }

    public string Name { get; private set; }

    /// <summary><c>+</c> və rəqəmlər.</summary>
    public string Phone { get; private set; }

    /// <summary>Bütün gecələrin qiyməti, manatla. İstək yazılandan sonra dəyişmir.</summary>
    public int Total { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    /// <summary>Qonaq "Göndərdim" düyməsini basıb. Behin gəldiyini sübut etmir.</summary>
    public DateTimeOffset? SaidPaidAt { get; private set; }

    public DateTimeOffset? ConfirmedAt { get; private set; }

    /// <exception cref="DomainException">Məlumat düzgün deyil.</exception>
    public static Booking Request(UnitId unit, DateRange range, int guests, string? name, string? phone, int total, DateTimeOffset now)
    {
        // Ad Telegram mesajına düşür: bir sətir olmalıdır.
        name = Conversation.Clean(name).ReplaceLineEndings(" ");
        phone = PhoneNumber.Parse(phone) ?? throw new DomainException("Telefon nömrəsi düzgün deyil.");

        if (name.Length is < 2 or > MaxNameLength)
        {
            throw new DomainException($"Ad 2-{MaxNameLength} hərf olmalıdır.");
        }

        if (range.Nights > MaxNights)
        {
            throw new DomainException($"Ən çox {MaxNights} gecə.");
        }

        if (guests < 1 || guests > MaxGuests(unit))
        {
            throw new DomainException("Qonaq sayı bu hissəyə uyğun deyil.");
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(total, Deposit);

        return new Booking
        {
            Id = Guid.NewGuid(),
            Unit = unit,
            Range = range,
            Guests = guests,
            Name = name,
            Phone = phone,
            Total = total,
            CreatedAt = now,
            ExpiresAt = now + HoldTime,
        };
    }

    public static int MaxGuests(UnitId unit) => unit switch
    {
        UnitId.Floor1 => 6,
        UnitId.Floor2 => 8,
        UnitId.WholeHouse => 14,
        _ => throw new DomainException($"Naməlum bölmə: {(int)unit}"),
    };

    public BookingStatus StatusAt(DateTimeOffset now) =>
        ConfirmedAt is not null ? BookingStatus.Confirmed : now < ExpiresAt ? BookingStatus.Waiting : BookingStatus.Expired;

    /// <summary>Eyni gecəyə iki istək ola bilməz. Bütün ev hər iki mərtəbə deməkdir.</summary>
    public bool Conflicts(UnitId unit, DateRange range) =>
        Range.Overlaps(range) && (unit == Unit || unit == UnitId.WholeHouse || Unit == UnitId.WholeHouse);

    public void SayPaid(DateTimeOffset now) => SaidPaidAt ??= now;

    public void Confirm(DateTimeOffset now) => ConfirmedAt ??= now;
}

public static class PhoneNumber
{
    /// <summary><c>050 123 45 67</c> və <c>+994 50 123 45 67</c> eyni nömrədir. Başqa ölkənin nömrəsi <c>+</c> və ya <c>00</c> ilə yazılır.</summary>
    /// <returns><c>null</c> — nömrə deyil.</returns>
    public static string? Parse(string? text)
    {
        text = (text ?? string.Empty).Trim();
        var digits = string.Concat(text.Where(char.IsAsciiDigit));

        if (text.Any(letter => !char.IsAsciiDigit(letter) && letter is not ('+' or ' ' or '-' or '(' or ')')))
        {
            return null;
        }

        var full = text.StartsWith('+') ? digits
            : digits.StartsWith("00", StringComparison.Ordinal) ? digits[2..]
            : digits.Length == 10 && digits[0] == '0' ? $"994{digits[1..]}"
            : digits.Length == 12 && digits.StartsWith("994", StringComparison.Ordinal) ? digits
            : string.Empty;

        return full.Length is >= 9 and <= 15 ? $"+{full}" : null;
    }
}
