using System.Text.RegularExpressions;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Common;
using CalendarEvent = Ical.Net.CalendarComponents.CalendarEvent;
using IcalCalendar = Ical.Net.Calendar;

namespace QubaGarden.Infrastructure.Calendar;

/// <summary>
/// iCal mətnini <see cref="ImportedEvent"/> siyahısına çevirir (Ical.Net).
/// </summary>
/// <remarks>
/// <para>
/// Yalnız parse edir — şəbəkə, baza, qərar yoxdur (SRP). Ona görə şəbəkəsiz test olunur.
/// </para>
/// <para>
/// Pozuq mətndə istisna atır. Yarımçıq nəticə qaytarmaq təhlükəlidir: oxunmamış
/// hadisə "ləğv olunub" kimi görünüb dolu günü açardı.
/// </para>
/// </remarks>
public sealed partial class IcsParser : IIcsParser
{
    /// <summary>
    /// Mənbə mətnindəki <c>UID</c> dəyərləri.
    /// </summary>
    /// <remarks>
    /// Ical.Net <c>UID</c>-i olmayan hadisəyə <b>təsadüfi GUID uydurur</b> və bu GUID
    /// hər yükləmədə dəyişir. Belə hadisə qəbul edilsəydi, hər çəkilişdə "yeni" sayılıb
    /// blok sonsuz silinib-yaradılardı. Ona görə UID-in həqiqətən feed-dən gəldiyi
    /// mənbə mətni üzərində yoxlanılır.
    /// </remarks>
    [GeneratedRegex(@"^UID(?:;[^:\r\n]*)?:(?<value>.*)$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex UidProperty { get; }

    /// <summary>RFC 5545 sətir qatlanması: yeni sətir + boşluq davamdır, sətir sonu deyil.</summary>
    [GeneratedRegex(@"\r?\n[ \t]")]
    private static partial Regex LineFold { get; }

    /// <summary>
    /// Platformanın öz rezervasiyası olmayan bloklar: başqa təqvimdən idxal etdiyi və ya
    /// panelində əl ilə bağlanan günlər. İkisi feed-də eyni görünür.
    /// </summary>
    /// <remarks>
    /// Rezervasiya sayılmır, çünki idxal olunmuş gün mənbəyini itirib: Booking rezervasiyası Airbnb-dən
    /// "Airbnb bloku" kimi qayıdır və Booking-ə geri göndərilərdi (ADR-0008). Siyahı dəqiq
    /// mətnlərdir — tanınmayan hadisə rezervasiya sayılır, yəni gün bağlı qalır.
    /// </remarks>
    private static readonly HashSet<string> NotOwnReservation = new(StringComparer.OrdinalIgnoreCase)
    {
        "Airbnb (Not available)",
        "Blocked", // VRBO
    };

    /// <inheritdoc />
    public IReadOnlyList<ImportedEvent> Parse(string ics)
    {
        var calendarEvents = Load(ics);
        if (calendarEvents.Count == 0)
        {
            return [];
        }

        var sourceUids = ReadSourceUids(ics);

        return [.. calendarEvents
            .Select(calendarEvent => ToImportedEvent(calendarEvent, sourceUids))
            .OfType<ImportedEvent>()];
    }

    /// <inheritdoc />
    public IReadOnlyList<DateRange> ParseClosures(string ics) =>
        DateRanges.Normalize(Load(ics)
            .Where(calendarEvent => !IsCancelled(calendarEvent) && !IsOwnReservation(calendarEvent))
            .Select(ReadRange)
            .OfType<DateRange>());

    private static IReadOnlyCollection<CalendarEvent> Load(string ics)
    {
        ArgumentNullException.ThrowIfNull(ics);

        if (string.IsNullOrWhiteSpace(ics))
        {
            // Boş mətn pozuq deyil — bəzi platformalar hadisə olmayanda belə qaytarır.
            return [];
        }

        IcalCalendar? calendar;

        try
        {
            calendar = IcalCalendar.Load(ics);
        }
        catch (Exception error) when (error is not OutOfMemoryException and not OperationCanceledException)
        {
            // Domain qaydası pozulmayıb — gələn mətn pozuqdur, bu Infrastructure xətasıdır.
            throw new FormatException($"iCal mətni oxunmadı: {error.Message}", error);
        }

        if (calendar is null)
        {
            throw new FormatException("iCal mətni oxunmadı: VCALENDAR tapılmadı.");
        }

        return [.. calendar.Events];
    }

    private static HashSet<string> ReadSourceUids(string ics)
    {
        var unfolded = LineFold.Replace(ics, string.Empty);
        var uids = new HashSet<string>(StringComparer.Ordinal);

        foreach (Match match in UidProperty.Matches(unfolded))
        {
            var value = match.Groups["value"].Value.Trim();
            if (value.Length > 0)
            {
                uids.Add(value);
            }
        }

        return uids;
    }

    private static ImportedEvent? ToImportedEvent(CalendarEvent calendarEvent, HashSet<string> sourceUids)
    {
        if (IsCancelled(calendarEvent) || !IsOwnReservation(calendarEvent))
        {
            return null;
        }

        var uid = calendarEvent.Uid?.Trim();
        if (string.IsNullOrEmpty(uid) || !sourceUids.Contains(uid))
        {
            // Feed-də UID yoxdur: Ical.Net onu uydurub. Təkrar çəkilişdə tanınmayacağına
            // görə buraxılır — sonsuz silinib-yaradılmaqdansa nəzərə alınmaması təhlükəsizdir.
            return null;
        }

        return ReadRange(calendarEvent) is { } range ? new ImportedEvent(uid, range) : null;
    }

    private static bool IsOwnReservation(CalendarEvent calendarEvent) =>
        !NotOwnReservation.Contains(calendarEvent.Summary?.Trim() ?? string.Empty);

    private static DateRange? ReadRange(CalendarEvent calendarEvent)
    {
        if (calendarEvent.DtStart?.Date is not { } start)
        {
            return null;
        }

        // DTEND yoxdursa bir gecə sayılır (RFC 5545, DATE dəyəri üçün).
        // Saatlı hadisədə DTEND-in tarix hissəsi çıxış günüdür: [giriş, çıxış)
        // yarıaçıq aralığı ilə eynidir, ona görə saat atılır.
        var end = calendarEvent.DtEnd?.Date ?? start.AddDays(1);

        // Pozuq və ya sıfır uzunluqlu aralıq: bir gecəyə yuvarlaqlaşdırılır.
        // Atmaq olmaz — platforma o günü dolu sayır.
        if (end <= start)
        {
            end = start.AddDays(1);
        }

        return new DateRange(start, end);
    }

    /// <summary>
    /// Ləğv olunmuş hadisə dolu gün yaratmır.
    /// </summary>
    private static bool IsCancelled(CalendarEvent calendarEvent) =>
        calendarEvent.Status?.Trim().Equals("CANCELLED", StringComparison.OrdinalIgnoreCase) == true;
}
