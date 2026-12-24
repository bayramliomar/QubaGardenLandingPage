using QubaGarden.Application.Abstractions;

namespace QubaGarden.Admin.Endpoints;

internal static class HistoryEndpoints
{
    private const int Length = 100;

    public static void MapHistory(this RouteGroupBuilder api) =>
        api.MapGet("/history", async (IAuditReader audit, CancellationToken cancellationToken) =>
            Results.Ok((await audit.GetLatestAsync(Length, cancellationToken).ConfigureAwait(false))
                .Select(entry => new { entry.OccurredAt, entry.Action, entry.Unit, entry.Actor, entry.Details })));
}
