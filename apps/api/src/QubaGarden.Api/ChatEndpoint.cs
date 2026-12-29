using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Bookings;
using QubaGarden.Application.Chat;
using QubaGarden.Domain.Chat;
using QubaGarden.Domain.Units;
using QubaGarden.Infrastructure;
using QubaGarden.Infrastructure.Chat;

namespace QubaGarden.Api;

/// <param name="Id">Davam edən söhbətin nömrəsi; birinci sualda yoxdur.</param>
internal sealed record ChatRequest(Guid? Id, string? Text);

/// <summary>
/// <c>GET /v1/chat</c> — söhbət açıqdırmı; <c>POST /v1/chat</c> — sual və cavab.
/// </summary>
/// <remarks>Açıqdır və hər cavab pul xərcləyir: hədlər <see cref="AnswerGuest"/>-dədir. Sual və cavab log-a yazılmır.</remarks>
internal static partial class ChatEndpoint
{
    private const string Path = "/v1/chat";

    private const string Concurrency = "chat";

    private const int MaxBodyBytes = 4096;

    public static IServiceCollection AddChat(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(ChatOptions.Section).Get<ChatOptions>() ?? new ChatOptions();
        services.AddChatStore();
        services.AddBookingStore();
        services.AddScoped<ForgetConversations>();
        services.AddHostedService<ChatCleanup>();
        services.AddSingleton(options);

        // Eyni anda çoxlu sual həm serveri, həm xərc həddini aşa bilərdi.
        services.AddRateLimiter(limiter => limiter
            .AddPolicy(Concurrency, _ => RateLimitPartition.GetConcurrencyLimiter(
                Concurrency, _ => new ConcurrencyLimiterOptions { PermitLimit = 4, QueueLimit = 8 })));

        if (options.IsEnabled)
        {
            services.AddAssistant(options);
            services.AddSingleton(new ChatLimits(options.MaxCost));
            services.AddScoped<CheckStay>();
            services.AddScoped<AnswerGuest>();
        }

        return services;
    }

    public static void MapChat(this WebApplication app)
    {
        var isEnabled = app.Services.GetRequiredService<ChatOptions>().IsEnabled;

        app.MapGet(Path, (HttpResponse response) =>
        {
            response.Headers.CacheControl = "no-cache";
            return Results.Ok(new { Enabled = isEnabled });
        });

        if (isEnabled)
        {
            app.MapPost(Path, HandleAsync)
                .WithMetadata(new RequestSizeLimitAttribute(MaxBodyBytes))
                .RequireRateLimiting(Concurrency);
        }
    }

    private static async Task<IResult> HandleAsync(
        ChatRequest request, AnswerGuest answerGuest, HttpRequest http, ILoggerFactory loggers, CancellationToken cancellationToken)
    {
        if (Conversation.Clean(request.Text).Length is 0 or > Conversation.MaxTextLength)
        {
            return Results.BadRequest();
        }

        var logger = loggers.CreateLogger(typeof(ChatEndpoint));

        try
        {
            var answer = await answerGuest
                .ExecuteAsync(request.Id, request.Text!, VisitorAddress.Of(http.Headers), cancellationToken)
                .ConfigureAwait(false);

            switch (answer.Outcome)
            {
                // Saxlanan cavabda Text null-dur, sayt qonağı WhatsApp-a yönəldir.
                case ChatOutcome.Answered or ChatOutcome.Blocked:
                    return Results.Ok(new { Id = answer.ConversationId, answer.Text, Stay = Describe(answer.Stay) });
                case ChatOutcome.LimitReached:
                    return Results.StatusCode(StatusCodes.Status429TooManyRequests);
                case ChatOutcome.BudgetSpent:
                    LogBudgetSpent(logger);
                    return Results.StatusCode(StatusCodes.Status429TooManyRequests);
                default:
                    return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }
        }
        catch (AssistantException error)
        {
            LogFailed(logger, error);
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }

    private static object? Describe(Stay? stay) => stay is null
        ? null
        : new
        {
            stay.CheckIn,
            stay.CheckOut,
            Free = stay.Units.ToDictionary(unit => Name(unit.Unit), unit => unit.IsFree),
            // Rezervasiya qurulmayıbsa boşdur: sayt düyməni göstərmir.
            Prices = stay.Units.Where(unit => unit.Price is not null).ToDictionary(unit => Name(unit.Unit), unit => unit.Price!.Total),
        };

    private static string Name(UnitId unit) => unit switch
    {
        UnitId.Floor1 => "floor1",
        UnitId.Floor2 => "floor2",
        _ => "wholeHouse",
    };

    [LoggerMessage(Level = LogLevel.Error, Message = "Saytdakı söhbət cavab vermədi")]
    private static partial void LogFailed(ILogger logger, Exception error);

    [LoggerMessage(Level = LogLevel.Error, Message = "Saytdakı söhbətin aylıq xərc həddi dolub, qonaqlar WhatsApp-a yönləndirilir")]
    private static partial void LogBudgetSpent(ILogger logger);
}

/// <summary>Saatda bir dəfə vaxtı keçmiş söhbətləri və təsdiqlənməmiş istəkləri silir.</summary>
internal sealed partial class ChatCleanup(
    IServiceScopeFactory scopeFactory, TimeProvider timeProvider, ILogger<ChatCleanup> logger) : BackgroundService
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
                    await scope.ServiceProvider.GetRequiredService<ForgetConversations>().ExecuteAsync(stoppingToken).ConfigureAwait(false);
                    await scope.ServiceProvider.GetRequiredService<ForgetBookings>().ExecuteAsync(stoppingToken).ConfigureAwait(false);
                }
            }
            catch (Exception error) when (error is not OperationCanceledException and not OutOfMemoryException)
            {
                LogFailed(logger, error);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Köhnə söhbətlər silinmədi")]
    private static partial void LogFailed(ILogger logger, Exception error);
}
