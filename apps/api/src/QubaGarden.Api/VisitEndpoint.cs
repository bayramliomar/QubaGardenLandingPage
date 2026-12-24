using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using QubaGarden.Application.Visits;

namespace QubaGarden.Api;

internal sealed record VisitRequest(Guid Id, int Seconds, string[]? Actions);

/// <summary><c>POST /v1/visits</c> — sayt açılanda və bağlananda brauzer göndərir.</summary>
/// <remarks>
/// Açıqdır, ona görə saxta sorğu mümkündür: bu rəqəmlər yalnız statistikadır, heç bir qərar onlardan asılı deyil.
/// Ünvan və ölkə başlıqlardan gəlir: sorğu bura Cloudflare və Vercel-dən keçib çatır.
/// </remarks>
internal static partial class VisitEndpoint
{
    private const int MaxBodyBytes = 2048;

    public static void MapVisits(this IEndpointRouteBuilder app) =>
        app.MapPost("/v1/visits", HandleAsync).WithMetadata(new RequestSizeLimitAttribute(MaxBodyBytes));

    private static async Task<IResult> HandleAsync(
        VisitRequest request, RecordVisit recordVisit, HttpRequest http, CancellationToken cancellationToken)
    {
        if (request.Id == Guid.Empty)
        {
            return Results.BadRequest();
        }

        var agent = http.Headers.UserAgent.ToString();
        if (agent.Length > 0 && !Robot().IsMatch(agent))
        {
            await recordVisit.ExecuteAsync(
                    request.Id, request.Seconds, request.Actions ?? [], CountryOf(http.Headers), AddressOf(http.Headers), cancellationToken)
                .ConfigureAwait(false);
        }

        return Results.NoContent();
    }

    /// <summary>Vercel-in dediyi ölkə yalnız Cloudflare olmayanda düzdür, yoxsa Cloudflare-in serverinin ölkəsidir.</summary>
    private static string? CountryOf(IHeaderDictionary headers) =>
        headers["CF-IPCountry"] is [{ } country] ? country
        : headers["CF-Connecting-IP"].Count == 0 ? headers["X-Vercel-IP-Country"].ToString()
        : null;

    private static string? AddressOf(IHeaderDictionary headers)
    {
        var value = headers["CF-Connecting-IP"] is [{ } visitor] ? visitor : headers["X-Forwarded-For"].ToString().Split(',')[0];
        return IPAddress.TryParse(value.Trim(), out var address) ? address.ToString() : null;
    }

    [GeneratedRegex("bot|crawl|spider|slurp|headless|lighthouse|preview|facebookexternalhit|curl|python|wget|monitor", RegexOptions.IgnoreCase)]
    private static partial Regex Robot();
}

/// <summary>Saatda bir dəfə vaxtı keçmiş internet ünvanlarını silir.</summary>
internal sealed partial class VisitCleanup(
    IServiceScopeFactory scopeFactory, TimeProvider timeProvider, ILogger<VisitCleanup> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, timeProvider);

        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
        {
            try
            {
                var scope = scopeFactory.CreateAsyncScope();
                await using (scope.ConfigureAwait(false))
                {
                    await scope.ServiceProvider.GetRequiredService<ForgetVisitors>().ExecuteAsync(stoppingToken).ConfigureAwait(false);
                }
            }
            catch (Exception error) when (error is not OperationCanceledException and not OutOfMemoryException)
            {
                LogFailed(logger, error);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Köhnə internet ünvanları silinmədi")]
    private static partial void LogFailed(ILogger logger, Exception error);
}
