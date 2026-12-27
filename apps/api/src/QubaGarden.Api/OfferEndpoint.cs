using Microsoft.AspNetCore.Mvc;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Partnership;
using QubaGarden.Infrastructure;
using QubaGarden.Infrastructure.Mail;

namespace QubaGarden.Api;

internal sealed record OfferRequest(string? Topic, string? Name, string? Email, string? Text);

/// <summary>
/// <c>GET /v1/offer</c> — maillə göndərmək olurmu; <c>POST /v1/offer</c> — əməkdaşlıq təklifi.
/// </summary>
/// <remarks>Açıqdır: hədlər <see cref="OfferLimits"/>-dədir. Yazılan mətn və ünvanlar log-a düşmür.</remarks>
internal static partial class OfferEndpoint
{
    private const string Path = "/v1/offer";

    private const int MaxBodyBytes = 8192;

    public static IServiceCollection AddOffers(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(MailOptions.Section).Get<MailOptions>() ?? new MailOptions();
        services.AddSingleton(options);

        if (options.IsEnabled)
        {
            services.AddOfferMail(options);
            services.AddSingleton<OfferLimits>();
            services.AddScoped<SendOffer>();
        }

        return services;
    }

    public static void MapOffers(this WebApplication app)
    {
        var isEnabled = app.Services.GetRequiredService<MailOptions>().IsEnabled;

        app.MapGet(Path, (HttpResponse response) =>
        {
            response.Headers.CacheControl = "no-cache";
            return Results.Ok(new { Enabled = isEnabled });
        });

        if (isEnabled)
        {
            app.MapPost(Path, HandleAsync).WithMetadata(new RequestSizeLimitAttribute(MaxBodyBytes));
        }
    }

    private static async Task<IResult> HandleAsync(
        OfferRequest request, SendOffer sendOffer, HttpRequest http, ILoggerFactory loggers, CancellationToken cancellationToken)
    {
        try
        {
            var outcome = await sendOffer
                .ExecuteAsync(
                    Offer.TryCreate(request.Topic, request.Name, request.Email, request.Text),
                    VisitorAddress.Of(http.Headers), cancellationToken)
                .ConfigureAwait(false);

            return outcome switch
            {
                OfferOutcome.Sent => Results.NoContent(),
                OfferOutcome.LimitReached => Results.StatusCode(StatusCodes.Status429TooManyRequests),
                _ => Results.BadRequest(),
            };
        }
        catch (OfferMailException error)
        {
            LogFailed(loggers.CreateLogger(typeof(OfferEndpoint)), error);
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Əməkdaşlıq təklifi maillə getmədi")]
    private static partial void LogFailed(ILogger logger, Exception error);
}
