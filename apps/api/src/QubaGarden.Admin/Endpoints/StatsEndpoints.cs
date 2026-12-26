using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Visits;

namespace QubaGarden.Admin.Endpoints;

internal static class StatsEndpoints
{
    private static readonly int[] Periods = [1, 7, 30, 90, 365, 1825];

    public static void MapStats(this RouteGroupBuilder api)
    {
        api.MapGet("/stats", GetAsync);
        api.MapGet("/stats/visits", GetVisitsAsync);
    }

    private static async Task<IResult> GetAsync(int days, GetVisitStats stats, IVisitReader reader, IOwnerVisits owner, CancellationToken cancellationToken)
    {
        if (!Periods.Contains(days))
        {
            return NoSuchPeriod();
        }

        var result = await stats.ForLastAsync(days, cancellationToken).ConfigureAwait(false);

        return Results.Ok(new
        {
            result.Days.Start,
            result.Days.End,
            result.Totals,
            result.Previous,
            result.ChangePercent,
            result.CountedSince,
            OwnerVisits = await owner.CountOwnerAsync(result.Days, cancellationToken).ConfigureAwait(false),
            Countries = result.Countries.Select(country => new { Code = country.Name ?? string.Empty, Name = VisitNames.OfCountry(country.Name), country.Count }),
            Actions = result.Actions.Select(action => action with { Name = VisitNames.OfAction(action.Name) }),
            Days = await reader.GetDaysAsync(result.Days, cancellationToken).ConfigureAwait(false),
            PreviousDays = await reader.GetDaysAsync(result.PreviousPeriod, cancellationToken).ConfigureAwait(false),
        });
    }

    /// <param name="country">Ölkə kodu; boş — ölkəsi bilinməyənlər; yoxdursa — hamısı.</param>
    private static async Task<IResult> GetVisitsAsync(
        int days, string? country, GetVisitStats stats, GetVisitors visitors, CancellationToken cancellationToken) =>
        Periods.Contains(days)
            ? Results.Ok(await visitors.ExecuteAsync(stats.LastDays(days), country, cancellationToken).ConfigureAwait(false))
            : NoSuchPeriod();

    private static IResult NoSuchPeriod() => Results.Problem("Belə dövr yoxdur.", statusCode: StatusCodes.Status400BadRequest);
}
