using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Alerts;
using QubaGarden.Domain.Common;

namespace QubaGarden.Application.Visits;

/// <param name="Previous">Əvvəlki eyni uzunluqda dövr; o vaxt hələ sayılmırdısa <c>null</c>.</param>
/// <param name="CountedSince">Sayılma dövrün ortasında başlayıbsa, həmin gün.</param>
public sealed record VisitStats(
    DateRange Days, DateRange PreviousPeriod, VisitTotals Totals, VisitTotals? Previous, DateOnly? CountedSince,
    IReadOnlyList<VisitCount> Countries, IReadOnlyList<VisitCount> Actions)
{
    /// <summary>Nəfər sayının faizlə dəyişməsi; müqayisə mümkün deyilsə <c>null</c>.</summary>
    public int? ChangePercent => Previous is { People: > 0 } previous
        ? (int)Math.Round(100.0 * (Totals.People - previous.People) / previous.People, MidpointRounding.AwayFromZero)
        : null;
}

/// <summary>Bir dövrün statistikası və əvvəlki dövrlə müqayisəsi.</summary>
public sealed class GetVisitStats(IVisitReader reader, TimeProvider timeProvider)
{
    /// <summary>Bu gün daxil olmaqla son <paramref name="count"/> gün.</summary>
    public DateRange LastDays(int count)
    {
        var tomorrow = BakuTime.DayOf(timeProvider.GetUtcNow()).AddDays(1);
        return new DateRange(tomorrow.AddDays(-count), tomorrow);
    }

    public Task<VisitStats> ForLastAsync(int count, CancellationToken cancellationToken = default)
    {
        var days = LastDays(count);
        return ExecuteAsync(days, new DateRange(days.Start.AddDays(-count), days.Start), cancellationToken);
    }

    public async Task<VisitStats> ExecuteAsync(DateRange days, DateRange previous, CancellationToken cancellationToken = default)
    {
        var first = await reader.GetFirstDayAsync(cancellationToken).ConfigureAwait(false);

        return new VisitStats(
            days,
            previous,
            await reader.GetTotalsAsync(days, cancellationToken).ConfigureAwait(false),
            first <= previous.Start ? await reader.GetTotalsAsync(previous, cancellationToken).ConfigureAwait(false) : null,
            first > days.Start ? first : null,
            await reader.GetCountriesAsync(days, cancellationToken).ConfigureAwait(false),
            await reader.GetActionsAsync(days, cancellationToken).ConfigureAwait(false));
    }
}
