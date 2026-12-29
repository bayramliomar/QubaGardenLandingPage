using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Telemetry;
using QubaGarden.Application.Abstractions;
using QubaGarden.Infrastructure.Calendar;
using QubaGarden.Infrastructure.Chat;
using QubaGarden.Infrastructure.Content;
using QubaGarden.Infrastructure.Diagnostics;
using QubaGarden.Infrastructure.Mail;
using QubaGarden.Infrastructure.Persistence;
using QubaGarden.Infrastructure.Persistence.Repositories;
using QubaGarden.Infrastructure.Security;
using QubaGarden.Infrastructure.Telegram;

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

        services.AddScoped<IBlockReader, BlockRepository>();
        services.AddScoped<IPlatformClosureReader, PlatformClosureReader>();
        services.AddScoped<IChannelListingReader, ChannelListingRepository>();

        services.AddSingleton(TimeProvider.System);

        return services;
    }

    /// <summary>İxrac təqvimi və tokenləri — yalnız API istifadə edir.</summary>
    public static IServiceCollection AddCalendarExport(this IServiceCollection services)
    {
        services.AddSingleton<IIcsWriter, IcsWriter>();
        services.AddScoped<IExportTokenWriter, ExportTokenWriter>();

        return services;
    }

    /// <summary>Saytın şəkil, video və mətnlərini oxumaq, girişlərini saymaq — açıq API üçün.</summary>
    public static IServiceCollection AddSiteContent(this IServiceCollection services)
    {
        services.AddOptions<MediaOptions>()
            .BindConfiguration(MediaOptions.Section)
            .Validate(
                media => media.LocalPath.Length > 0 && media.PublicBaseUrl.EndsWith('/'),
                "Media:LocalPath və Media:PublicBaseUrl ('/' ilə bitən) təyin edilməlidir.")
            .ValidateOnStart();
        services.AddScoped<ISiteContentReader, SiteContentStore>();
        services.AddScoped<ISiteTextReader, SiteTextStore>();
        services.AddScoped<IVisitStore, VisitStore>();

        return services;
    }

    /// <summary>Panelin yazma imkanları — yalnız Admin istifadə edir.</summary>
    public static IServiceCollection AddAdmin(this IServiceCollection services)
    {
        services.AddSiteContent();
        services.AddScoped<ISiteContentStore, SiteContentStore>();
        services.AddScoped<ISiteTextStore, SiteTextStore>();
        services.AddSingleton<IMediaStorage, LocalMediaStorage>();
        services.AddScoped<IManualBlockWriter, ManualBlockWriter>();
        services.AddScoped<IAdminStore, AdminStore>();
        services.AddScoped<IAuditReader, AdminStore>();
        services.AddScoped<IOwnerVisits, VisitStore>();
        services.AddScoped<IVisitReader, VisitStore>();
        services.AddScoped<IAddressLog, AddressLog>();
        services.AddScoped<IChatReader, ChatStore>();
        services.AddScoped<IAssistantNotesStore, ChatStore>();
        services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();
        services.AddSingleton<ISecretTokens, SecretTokens>();
        services.AddSingleton<ITotp, Totp>();

        return services;
    }

    /// <summary>Xəbərdarlıq üçün oxunanlar — yalnız Bot istifadə edir.</summary>
    public static IServiceCollection AddAlerts(this IServiceCollection services)
    {
        services.AddScoped<IAlertSource, AlertSource>();
        services.AddScoped<IChatTotals, ChatStore>();
        services.AddScoped<IVisitReader, VisitStore>();
        services.AddScoped<IAddressLog, AddressLog>();
        services.AddSingleton<IErrorReports>(provider => new ErrorReportDirectory(provider.GetRequiredService<IConfiguration>()));
        services.AddSingleton<IBackupFiles, BackupDirectory>();
        services.AddHttpClient<IServiceProbe, LocalServiceProbe>(client => client.Timeout = TimeSpan.FromSeconds(5))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false })
            .RemoveAllLoggers();

        return services;
    }

    /// <summary>
    /// Xətaları botun oxuduğu qovluğa da yazır. <c>Errors:Path</c> yoxdursa (lokal) heç nə etmir.
    /// </summary>
    public static ILoggingBuilder AddErrorReports(this ILoggingBuilder logging, IConfiguration configuration, string service)
    {
        ArgumentNullException.ThrowIfNull(logging);
        ArgumentNullException.ThrowIfNull(configuration);

        return configuration[ErrorReportDirectory.PathSetting] is { Length: > 0 } path
            ? logging.AddProvider(new ErrorReportLogger(service, new ErrorReportDirectory(path), TimeProvider.System))
            : logging;
    }

    /// <summary>Söhbətlərin saxlanması. Açar olmayanda da lazımdır: vaxtı keçmiş söhbətlər silinməlidir.</summary>
    public static IServiceCollection AddChatStore(this IServiceCollection services) => services.AddScoped<IChatStore, ChatStore>();

    /// <summary>Rezervasiya istəkləri — açıq API yazır, bot təsdiqləyir.</summary>
    public static IServiceCollection AddBookingStore(this IServiceCollection services)
    {
        services.AddScoped<IBookingStore, BookingStore>();
        services.AddScoped<IDiscountStore, BookingStore>();

        return services;
    }

    /// <summary>Dil modeli — yalnız API istifadə edir. <c>api.anthropic.com</c>-dan başqa ünvana çıxmır.</summary>
    public static IServiceCollection AddAssistant(this IServiceCollection services, ChatOptions options)
    {
        services.AddHttpClient(nameof(ClaudeAssistant))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            })
            .RemoveAllLoggers();

        return services.AddSingleton<IAssistant>(provider => new ClaudeAssistant(
            options, provider.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(ClaudeAssistant))));
    }

    /// <summary>Məktub göndərmək — yalnız API istifadə edir. <c>smtp.gmail.com</c>-dan başqa ünvana çıxmır.</summary>
    public static IServiceCollection AddOfferMail(this IServiceCollection services, MailOptions options) =>
        services.AddSingleton<IOfferMail>(new GmailSender(options));

    /// <summary>Telegram-a mesaj göndərmək — yalnız Bot istifadə edir.</summary>
    public static IServiceCollection AddTelegram(this IServiceCollection services)
    {
        services.AddHttpClient<IBotMessenger, TelegramMessenger>(client =>
            {
                // Uzun gözləmə 25 saniyədir; hədd ondan böyük olmalıdır.
                client.Timeout = TimeSpan.FromSeconds(40);
                client.MaxResponseContentBufferSize = 5 * 1024 * 1024;
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            })
            // Bot açarı ünvanın içindədir.
            .RemoveAllLoggers();

        return services;
    }

    /// <summary>
    /// Feed çəkilişi və blok yazısı. Ayrıca metoddur, çünki yalnız Worker OTA-lara sorğu
    /// göndərir və blok yazır — API-nin bu imkanlara ehtiyacı yoxdur.
    /// </summary>
    public static IServiceCollection AddCalendarFeeds(this IServiceCollection services)
    {
        services.AddSingleton<FeedUrlProvider>();
        services.AddSingleton<IIcsParser, IcsParser>();
        services.AddScoped<ISyncWriter, SyncWriter>();

        // Bir cəhdin gecikməsi xəta deyil: arxasınca təkrar cəhd gəlir. Hamısı alınmasa, bunu worker özü yazır.
        services.Configure<TelemetryOptions>(options => options.SeverityProvider = arguments =>
            arguments.Event.Severity > ResilienceEventSeverity.Warning ? ResilienceEventSeverity.Warning : arguments.Event.Severity);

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
