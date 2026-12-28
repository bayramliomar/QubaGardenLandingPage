using System.Globalization;
using System.Text;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Alerts;
using QubaGarden.Domain.Common;

namespace QubaGarden.Application.Visits;

/// <summary>
/// Botun statistika mesajları: həftəlik (bazar ertəsi), aylıq (ayın 1-i), illik (1 yanvar).
/// Günlük özət yalnız soruşanda verilir. İnternet ünvanı mesaja yazılmır.
/// </summary>
public sealed class VisitReports(GetVisitStats stats, IVisitReader reader, IChatTotals chats, TimeProvider timeProvider)
{
    private const int TopCount = 5;

    /// <summary>Vaxt bölgüsü bundan çox girişə baxmır.</summary>
    private const int MaxJourneys = 5000;

    private const int LatestCount = 5;

    /// <summary>Telegram uzun mesajı qəbul etmir: qalan addımlar bir sətirdə cəmlənir.</summary>
    private const int MaxSteps = 12;

    /// <summary>Gecə mesaj getmir.</summary>
    private static readonly TimeOnly SendAfter = new(9, 0);

    private static readonly string[] Months =
        ["yanvar", "fevral", "mart", "aprel", "may", "iyun", "iyul", "avqust", "sentyabr", "oktyabr", "noyabr", "dekabr"];

    /// <summary>Vaxtı çatmış özətlər. İlk işə düşmədə keçmiş dövrlər göndərilmir.</summary>
    /// <param name="reportedUntil">Bu günə qədər (daxil) olan özətlər artıq göndərilib.</param>
    public async Task<(IReadOnlyList<string> Messages, DateOnly ReportedUntil)> FindDueAsync(
        DateOnly? reportedUntil, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var today = BakuTime.DayOf(now);

        if (reportedUntil is not { } last)
        {
            return ([], today);
        }

        if (last >= today || BakuTime.TimeOf(now) < SendAfter)
        {
            return ([], last);
        }

        var messages = new List<string>();
        for (var day = last.AddDays(1); day <= today; day = day.AddDays(1))
        {
            foreach (var (title, days, previous) in PeriodsEndingBefore(day))
            {
                var result = await stats.ExecuteAsync(days, previous, cancellationToken).ConfigureAwait(false);

                // Sayılma hələ başlamayıbsa, göstəriləsi heç nə yoxdur.
                if (result.Totals.Visits > 0)
                {
                    messages.Add(await DescribeAsync(title, result, cancellationToken).ConfigureAwait(false));
                }
            }
        }

        return (messages, today);
    }

    /// <summary><c>/stats</c> üçün: gün, həftə, ay, il və son 30 günün təfərrüatı.</summary>
    public async Task<string> DescribeNowAsync(CancellationToken cancellationToken = default)
    {
        var text = new StringBuilder("📊 Saytın statistikası\n");
        VisitStats? month = null;

        foreach (var (name, count) in new[] { ("Bu gün", 1), ("Son 7 gün", 7), ("Son 30 gün", 30), ("Son 1 il", 365) })
        {
            var result = await stats.ForLastAsync(count, cancellationToken).ConfigureAwait(false);
            // Bu gün hələ bitməyib: faiz səhər həmişə "azalıb" göstərərdi.
            var change = count > 1 ? Change(result) : result.Previous is { } day ? $" (dünən: {day.People})" : string.Empty;
            text.Append(CultureInfo.InvariantCulture, $"\n{name}: {result.Totals.People} nəfər{change}");
            month = count == 30 ? result : month;
        }

        text.Append("\n\nSon 30 gün:").Append(await DetailsAsync(month!, cancellationToken).ConfigureAwait(false));

        var now = timeProvider.GetUtcNow();
        var today = await chats.CountAsync(BakuTime.StartOf(BakuTime.DayOf(now)), cancellationToken).ConfigureAwait(false);
        var recent = await chats.CountAsync(now.AddDays(-30), cancellationToken).ConfigureAwait(false);
        var cost = await chats.GetCostAsync(cancellationToken).ConfigureAwait(false);
        text.Append(CultureInfo.InvariantCulture, $"\n\nQubi ilə söhbət:\n• Bu gün: {today}\n• Son 30 gün: {recent}, xərc {cost:0.00} $");

        return text.ToString();
    }

    /// <summary><c>/visitors</c> üçün: son girişlər və hər addımın vaxtı. İnternet ünvanı yazılmır.</summary>
    public async Task<string> DescribeLatestAsync(CancellationToken cancellationToken = default)
    {
        var journeys = await reader.GetJourneysAsync(stats.LastDays(30), LatestCount, cancellationToken).ConfigureAwait(false);

        return journeys.Count == 0
            ? "👣 Son 30 gündə sayta giriş olmayıb."
            : $"👣 Son girişlər\n\n{string.Join("\n\n", journeys.Select(Describe))}";
    }

    private static string Describe(StoredJourney journey)
    {
        var text = new StringBuilder(
            $"{VisitNames.OfCountry(journey.Country)}, {BakuTime.Format(journey.StartedAt)}\nSaytda qalıb: {Duration(journey.Seconds)}");
        var steps = VisitorSteps.Of(journey.Seconds, journey.Steps);

        foreach (var step in steps.Take(MaxSteps))
        {
            var floor = VisitNames.OfFloor(step.Floor);
            text.Append(CultureInfo.InvariantCulture, $"\n• {step.Name}{(floor is null ? string.Empty : $", {floor}")}: {Duration(step.Seconds)}");
        }

        if (steps.Count > MaxSteps)
        {
            text.Append(CultureInfo.InvariantCulture, $"\n• Daha {steps.Count - MaxSteps} addım: {Duration(steps.Skip(MaxSteps).Sum(step => step.Seconds))}");
        }

        if (steps.Count == 0 && journey.Actions.Count > 0)
        {
            text.Append("\nBasıb: ").AppendJoin(", ", journey.Actions.Select(VisitNames.OfAction));
        }

        return text.ToString();
    }

    private static IEnumerable<(string Title, DateRange Days, DateRange Previous)> PeriodsEndingBefore(DateOnly day)
    {
        if (day.DayOfWeek == DayOfWeek.Monday)
        {
            var start = day.AddDays(-7);
            yield return (
                $"📊 Həftəlik özət: {start:dd.MM} – {day.AddDays(-1):dd.MM.yyyy}",
                new DateRange(start, day), new DateRange(start.AddDays(-7), start));
        }

        if (day.Day == 1)
        {
            var start = day.AddMonths(-1);
            yield return (
                $"📊 Aylıq özət: {Months[start.Month - 1]} {start.Year}",
                new DateRange(start, day), new DateRange(start.AddMonths(-1), start));
        }

        if (day is { Day: 1, Month: 1 })
        {
            var start = day.AddYears(-1);
            yield return ($"📊 İllik özət: {start.Year}", new DateRange(start, day), new DateRange(start.AddYears(-1), start));
        }
    }

    private async Task<string> DescribeAsync(string title, VisitStats result, CancellationToken cancellationToken) =>
        $"{title}\n\nZiyarətçi: {result.Totals.People} nəfər{Change(result)}\nSayt açılıb: {result.Totals.Visits} dəfə"
        + await DetailsAsync(result, cancellationToken).ConfigureAwait(false);

    private async Task<string> DetailsAsync(VisitStats result, CancellationToken cancellationToken)
    {
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"\nSaytda orta vaxt: {Duration(result.Totals.AverageSeconds)}");

        if (result.CountedSince is { } since)
        {
            text.Append(CultureInfo.InvariantCulture, $"\nSayılma {since:dd.MM.yyyy} tarixindən başlayıb.");
        }

        AppendList(text, "Ölkələr", result.Countries, VisitNames.OfCountry, "nəfər");
        AppendList(text, "Saytda nə ediblər", result.Actions, VisitNames.OfAction, "dəfə");
        AppendTime(text, await reader.GetJourneysAsync(result.Days, MaxJourneys, cancellationToken).ConfigureAwait(false));
        return text.ToString();
    }

    private static void AppendTime(StringBuilder text, IReadOnlyList<StoredJourney> journeys)
    {
        var spent = journeys
            .SelectMany(journey => VisitorSteps.Of(journey.Seconds, journey.Steps))
            .GroupBy(step => step.Name)
            .Select(group => (Name: group.Key, Seconds: group.Sum(step => step.Seconds)))
            .Where(item => item.Seconds > 0)
            .OrderByDescending(item => item.Seconds)
            .ToList();
        var total = spent.Sum(item => item.Seconds);

        if (total == 0)
        {
            return;
        }

        text.Append("\n\nVaxt nəyə gedib:");
        foreach (var (name, seconds) in spent.Take(TopCount))
        {
            text.Append(CultureInfo.InvariantCulture, $"\n• {name}: {Duration(seconds)} ({100.0 * seconds / total:0}%)");
        }
    }

    private static void AppendList(
        StringBuilder text, string title, IReadOnlyList<VisitCount> items, Func<string?, string> nameOf, string unit)
    {
        if (items.Count == 0)
        {
            return;
        }

        text.Append(CultureInfo.InvariantCulture, $"\n\n{title}:");
        foreach (var item in items.Take(TopCount))
        {
            text.Append(CultureInfo.InvariantCulture, $"\n• {nameOf(item.Name)}: {item.Count} {unit}");
        }
    }

    private static string Change(VisitStats result) => result.ChangePercent switch
    {
        null => string.Empty,
        0 => " (dəyişməyib)",
        > 0 and var up => $" (↑ {up}%)",
        var down => $" (↓ {-down}%)",
    };

    private static string Duration(int seconds) => seconds < 60 ? $"{seconds} san" : $"{seconds / 60} dəq {seconds % 60} san";
}
