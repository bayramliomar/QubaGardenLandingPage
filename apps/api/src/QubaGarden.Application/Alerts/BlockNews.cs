using System.Globalization;
using System.Text.RegularExpressions;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Alerts;

/// <summary>
/// Dolan, açılan və tarixi dəyişən günlər. Mesaja yalnız platforma, mərtəbə və tarix düşür:
/// tarixçədəki mətnin qalanı heç vaxt göndərilmir.
/// </summary>
internal static partial class BlockNews
{
    public static readonly IReadOnlyList<string> Actions = [Created, Removed, Undone];

    private const string Created = "block.created";
    private const string Removed = "block.removed";
    private const string Undone = "block.undone";

    /// <summary>Telegram uzun mesajı qəbul etmir.</summary>
    private const int MaxListed = 20;

    /// <summary>
    /// Booking satışın hələ açılmadığı uzaq dövrü bağlı göstərir və sonunu hər gecə bir gün uzadır.
    /// Bu qədər uzun aralığın sonunun bu qədər sürüşməsi rezervasiya deyil.
    /// </summary>
    private const int ClosedSeasonNights = 60;
    private const int ClosedSeasonShift = 7;

    private sealed record Change(string Action, string Place, DateRange Days, DateTimeOffset At);

    /// <returns>Xəbər yoxdursa <c>null</c>.</returns>
    public static string? Describe(IEnumerable<AuditEntry> events, DateOnly today)
    {
        var changes = events.Select(Read).OfType<Change>().ToList();
        List<string> news = [];

        while (changes.Count > 0)
        {
            var change = changes[0];
            changes.RemoveAt(0);

            // Platforma tarixi dəyişəndə köhnə aralıq silinir, yenisi eyni anda yazılır.
            var other = change.Action == Undone ? null : changes.Find(next =>
                next.Action != change.Action && next.Action != Undone && next.Place == change.Place && next.At == change.At
                && next.Days.Overlaps(change.Days));

            if (other is not null)
            {
                changes.Remove(other);
                var (before, after) = change.Action == Removed ? (change.Days, other.Days) : (other.Days, change.Days);
                if (IsWorthTelling(before, after, today))
                {
                    news.Add($"🔁 Tarix dəyişdi: {change.Place}\nƏvvəl: {Format(before)}\nİndi: {Format(after)}");
                }
            }
            else if (change.Days.End > today)
            {
                // Bitmiş qalmanı platforma siyahıdan çıxarır: bu, ləğv deyil.
                news.Add($"{Title(change.Action)}: {change.Place}\n{Format(change.Days)}");
            }
        }

        return news.Count switch
        {
            0 => null,
            > MaxListed => $"{string.Join("\n\n", news.Take(MaxListed))}\n\nVə daha {news.Count - MaxListed} dəyişiklik. Hamısı paneldə, \"Tarixçə\" bölməsindədir.",
            _ => string.Join("\n\n", news),
        };
    }

    private static bool IsWorthTelling(DateRange before, DateRange after, DateOnly today)
    {
        var onlyPastChanged = before.End == after.End && before.Start <= today && after.Start <= today;
        var closedSeasonMoved = before.Start == after.Start
            && Math.Min(before.Nights, after.Nights) >= ClosedSeasonNights
            && Math.Abs(before.Nights - after.Nights) <= ClosedSeasonShift;

        return !onlyPastChanged && !closedSeasonMoved && (before.End > today || after.End > today);
    }

    private static Change? Read(AuditEntry entry)
    {
        var dates = Date().Matches(entry.Details);
        return dates.Count == 2
            && DateOnly.TryParseExact(dates[0].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start)
            && DateOnly.TryParseExact(dates[1].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var end)
            && start < end
                ? new Change(entry.Action, $"{Source(entry.Actor)}, {FindAlerts.NameOf(entry.Unit ?? UnitId.WholeHouse)}", new DateRange(start, end), entry.OccurredAt)
                : null;
    }

    private static string Title(string action) => action switch
    {
        Created => "📅 Günlər doldu",
        Undone => "↩️ Paneldəki dəyişiklik geri götürüldü",
        _ => "🔓 Günlər açıldı",
    };

    private static string Source(string actor) => actor switch
    {
        "Booking" => "Booking.com",
        "Airbnb" => "Airbnb",
        "Vrbo" => "VRBO",
        _ => "Paneldən",
    };

    private static string Format(DateRange days) =>
        $"Giriş: {days.Start:dd.MM.yyyy}, Çıxış: {days.End:dd.MM.yyyy} ({days.Nights} gecə)";

    [GeneratedRegex(@"[0-9]{4}-[0-9]{2}-[0-9]{2}", RegexOptions.CultureInvariant)]
    private static partial Regex Date();
}
