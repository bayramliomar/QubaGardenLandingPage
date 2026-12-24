using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using QubaGarden.Application.Abstractions;
using QubaGarden.Infrastructure.Calendar;
using QubaGarden.Infrastructure.Persistence;
using QubaGarden.Infrastructure.Persistence.Repositories;

namespace QubaGarden.Infrastructure;

/// <summary>Infrastructure qatının DI qeydiyyatı — kompozisiya kökü burada bitir.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<QubaGardenDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsHistoryTable("__migrations");
                npgsql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorCodesToAdd: null);
            }));

        // Oxuma portları. Yazma portu qəsdən qeydiyyatdan keçmir — shadow rejimdə
        // heç bir use case yaza bilməməlidir (ROADMAP Mərhələ 4).
        services.AddScoped<IBlockReader, BlockRepository>();
        services.AddScoped<IChannelListingReader, ChannelListingRepository>();

        // Parse saf əməliyyatdır — vəziyyət saxlamır.
        services.AddSingleton<IIcsParser, IcsParser>();

        return services;
    }

    /// <summary>
    /// Feed çəkilişi. Ayrıca metoddur, çünki yalnız Worker OTA-lara sorğu göndərir —
    /// API-nin bu imkana ehtiyacı yoxdur.
    /// </summary>
    public static IServiceCollection AddCalendarFeeds(this IServiceCollection services)
    {
        services.AddSingleton<FeedUrlProvider>();

        services.AddHttpClient<ICalendarFeedClient, CalendarFeedClient>(client =>
            {
                // Hədlər aşağıda və klientin özündədir; bu timeout onlardan əvvəl işə düşməməlidir.
                client.Timeout = Timeout.InfiniteTimeSpan;
                client.MaxResponseContentBufferSize = 5 * 1024 * 1024;
                client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; CalendarSync/1.0)");
                client.DefaultRequestHeaders.Accept.ParseAdd("text/calendar, text/plain;q=0.9");
            })
            // Redirect izlənilmir: allowlist-dən kənar hosta aparan yoldur.
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false })
            // Standart HTTP log-u sorğu ünvanını yazır, VRBO-da isə token yolun içindədir.
            .RemoveAllLoggers()
            .AddResilienceHandler("calendar-feed", pipeline => pipeline
                .AddRetry(new HttpRetryStrategyOptions
                {
                    MaxRetryAttempts = 3,
                    Delay = TimeSpan.FromSeconds(1),
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true,
                })
                .AddTimeout(TimeSpan.FromSeconds(10)));

        return services;
    }
}
