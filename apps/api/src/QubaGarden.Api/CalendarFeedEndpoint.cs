using QubaGarden.Application.Export;
using QubaGarden.Domain.Units;

namespace QubaGarden.Api;

/// <summary><c>GET /ical/{unit}.ics?token=…</c> — platformaların oxuduğu təqvim.</summary>
internal static class CalendarFeedEndpoint
{
    private static readonly Dictionary<string, UnitId> Units = new(StringComparer.Ordinal)
    {
        ["floor1"] = UnitId.Floor1,
        ["floor2"] = UnitId.Floor2,
        ["whole"] = UnitId.WholeHouse,
    };

    public static bool TryParseUnit(string slug, out UnitId unit) => Units.TryGetValue(slug, out unit);

    public static string Path(UnitId unit) => $"/ical/{Units.Single(entry => entry.Value == unit).Key}.ics";

    public static void MapCalendarFeed(this IEndpointRouteBuilder app) =>
        app.MapMethods("/ical/{unit}.ics", [HttpMethods.Get, HttpMethods.Head], HandleAsync);

    private static async Task<IResult> HandleAsync(
        string unit,
        string? token,
        GetExportFeed getFeed,
        HttpResponse response,
        CancellationToken cancellationToken)
    {
        response.Headers.CacheControl = "private, no-store";

        // Səbəb bildirilmir: səhv token, səhv bölmə və olmayan ünvan eyni görünür.
        if (string.IsNullOrWhiteSpace(token) || !TryParseUnit(unit, out var unitId))
        {
            return Results.NotFound();
        }

        var result = await getFeed.ExecuteAsync(unitId, token, cancellationToken).ConfigureAwait(false);

        return result.Status switch
        {
            ExportFeedStatus.Ready => Results.Text(result.Ics, "text/calendar; charset=utf-8"),
            ExportFeedStatus.NotReady => Results.StatusCode(StatusCodes.Status503ServiceUnavailable),
            _ => Results.NotFound(),
        };
    }
}
