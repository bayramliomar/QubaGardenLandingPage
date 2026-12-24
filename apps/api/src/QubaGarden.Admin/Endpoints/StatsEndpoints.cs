using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Visits;

namespace QubaGarden.Admin.Endpoints;

internal static class StatsEndpoints
{
    private const int MaxAddresses = 100;

    private static readonly int[] Periods = [1, 7, 30, 90, 365, 1825];

    public static void MapStats(this RouteGroupBuilder api) => api.MapGet("/stats", GetAsync);

    private static async Task<IResult> GetAsync(int days, GetVisitStats stats, IVisitReader reader, CancellationToken cancellationToken)
    {
        if (!Periods.Contains(days))
        {
            return Results.Problem("Belə dövr yoxdur.", statusCode: StatusCodes.Status400BadRequest);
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
            Countries = Name(result.Countries, VisitNames.OfCountry),
            Actions = Name(result.Actions, VisitNames.OfAction),
            Days = await reader.GetDaysAsync(result.Days, cancellationToken).ConfigureAwait(false),
            PreviousDays = await reader.GetDaysAsync(result.PreviousPeriod, cancellationToken).ConfigureAwait(false),
            Addresses = (await reader.GetAddressesAsync(result.Days, MaxAddresses, cancellationToken).ConfigureAwait(false))
                .Select(visitor => visitor with { Country = VisitNames.OfCountry(visitor.Country) }),
        });
    }

    private static IEnumerable<VisitCount> Name(IEnumerable<VisitCount> items, Func<string?, string> nameOf) =>
        items.Select(item => item with { Name = nameOf(item.Name) });
}
