using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Visits;

namespace QubaGarden.Application.Visits;

/// <param name="Seconds">Bölmədə qaldığı vaxt; əməliyyatda <c>null</c>.</param>
public sealed record VisitorStep(int At, string Name, string? Floor, int? Seconds);

public sealed record VisitorVisit(
    Guid Id, DateTimeOffset StartedAt, string Country, string? Address, int Seconds,
    IReadOnlyList<string> Actions, IReadOnlyList<VisitorStep> Steps);

/// <summary>Hər girişin ayrıca hekayəsi: nə qədər qalıb, hansı bölmələrə baxıb, nəyə basıb.</summary>
public sealed class GetVisitors(IVisitReader reader)
{
    public const int MaxVisits = 300;

    public async Task<IReadOnlyList<VisitorVisit>> ExecuteAsync(
        DateRange days, string? country, CancellationToken cancellationToken = default)
    {
        var visits = await reader.GetVisitsAsync(days, country, MaxVisits, cancellationToken).ConfigureAwait(false);
        return [.. visits.Select(visit => new VisitorVisit(
            visit.Id, visit.StartedAt, VisitNames.OfCountry(visit.Country), visit.Address, visit.Seconds,
            [.. visit.Actions.Select(VisitNames.OfAction)], StepsOf(visit)))];
    }

    private static List<VisitorStep> StepsOf(StoredVisit visit)
    {
        // Bölmə ekranda bir an qalandan sonra yazılır, basılan düymə isə dərhal: sıra vaxta görə qurulur.
        List<VisitStep> steps = [.. visit.Steps.Select(VisitStep.Parse).OfType<VisitStep>().OrderBy(step => step.At)];

        return [.. steps.Select((step, index) => new VisitorStep(
            step.At,
            step.IsSection ? VisitNames.OfSection(step.Name) : VisitNames.OfAction(step.Name),
            step.Floor,
            step.IsSection ? Math.Max(0, (steps.Skip(index + 1).FirstOrDefault(next => next.IsSection)?.At ?? visit.Seconds) - step.At) : null))];
    }
}
