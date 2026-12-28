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
            [.. visit.Actions.Select(VisitNames.OfAction)], VisitorSteps.Of(visit.Seconds, visit.Steps)))];
    }
}
