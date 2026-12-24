using QubaGarden.Application.Availability;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Api;

/// <summary><c>GET /v1/availability</c> — hər bölmənin bağlı günləri, paneldən bağlananlar daxil.</summary>
/// <remarks>
/// Açıqdır: yalnız tarix verir. Günün niyə bağlı olduğu, platforma və qeyd cavaba düşmür.
/// Sahələrin adı müqavilədir (bax: <see cref="SiteContentEndpoint"/>).
/// </remarks>
internal static class AvailabilityEndpoint
{
    private const int DaysAhead = 730;

    public static void MapAvailability(this IEndpointRouteBuilder app) => app.MapGet("/v1/availability", HandleAsync);

    private static async Task<IResult> HandleAsync(
        GetAvailability availability, TimeProvider timeProvider, HttpResponse response, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        // Bir gün geriyə: qonağın saat qurşağında hələ dünən ola bilər.
        var window = new DateRange(today.AddDays(-1), today.AddDays(DaysAhead));
        var units = await availability.ForAllUnitsAsync(window, cancellationToken).ConfigureAwait(false);

        response.Headers.CacheControl = "no-store";
        return Results.Ok(units.ToDictionary(
            unit => Name(unit.Unit),
            unit => unit.OccupiedRanges.Select(range => new { range.Start, range.End })));
    }

    private static string Name(UnitId unit) => unit switch
    {
        UnitId.Floor1 => "floor1",
        UnitId.Floor2 => "floor2",
        UnitId.WholeHouse => "wholeHouse",
        _ => throw new ArgumentOutOfRangeException(nameof(unit)),
    };
}
