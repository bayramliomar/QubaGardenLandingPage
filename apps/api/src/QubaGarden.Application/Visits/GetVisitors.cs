using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Visits;

namespace QubaGarden.Application.Visits;

/// <param name="Seconds">Növbəti addıma qədər keçən vaxt.</param>
/// <param name="IsAction">Qonaq nəyəsə basıb; yoxsa bölməyə baxıb.</param>
public sealed record VisitorStep(string Name, string? Floor, int Seconds, bool IsAction);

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

    /// <summary>Hər addım növbətiyə qədər, sonuncu isə girişin sonuna qədər çəkir: cəmi girişin vaxtına bərabərdir.</summary>
    private static List<VisitorStep> StepsOf(StoredVisit visit)
    {
        // Köhnə girişlərdə bölmə, onda basılan düymədən sonra yazıla bilərdi: eyni saniyədə əvvəl bölmə gəlir.
        List<VisitStep> steps =
        [
            .. visit.Steps.Select(VisitStep.Parse).OfType<VisitStep>().OrderBy(step => step.At).ThenBy(step => !step.IsSection),
        ];

        // Birinci addıma qədərki saniyələr səhifənin açılmasıdır və ona aiddir.
        int StartOf(int index) =>
            index == 0 ? 0 : index == steps.Count ? visit.Seconds : Math.Min(steps[index].At, visit.Seconds);

        return [.. steps.Select((step, index) => new VisitorStep(
            step.IsSection ? VisitNames.OfSection(step.Name) : VisitNames.OfAction(step.Name),
            step.Floor,
            StartOf(index + 1) - StartOf(index),
            !step.IsSection))];
    }
}
