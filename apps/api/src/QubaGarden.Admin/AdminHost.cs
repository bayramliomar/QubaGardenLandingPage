using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using QubaGarden.Admin.Endpoints;
using QubaGarden.Admin.Security;
using QubaGarden.Application.Admin;
using QubaGarden.Application.Bookings;
using QubaGarden.Application.Calendar;
using QubaGarden.Application.Chat;
using QubaGarden.Application.Content;
using QubaGarden.Application.Visits;
using QubaGarden.Infrastructure;
using QubaGarden.Infrastructure.Content;
using Serilog;

namespace QubaGarden.Admin;

/// <summary>
/// Admin panelin prosesi. Açıq API-dən ayrıdır: yazma imkanı yalnız burada var.
/// </summary>
public sealed class AdminHost
{
    private AdminHost()
    {
    }

    public static async Task<int> Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Serverin adı cavabda görünmür (SECURITY.md §5).
        builder.WebHost.ConfigureKestrel(kestrel =>
        {
            kestrel.AddServerHeader = false;
            kestrel.Limits.MaxRequestBodySize = 64 * 1024;
        });

        // Konsola Serilog yazır; ikinci yol yalnız botun xəta qovluğudur.
        builder.Logging.ClearProviders().AddErrorReports(builder.Configuration, "admin");
        builder.Host.UseSerilog((context, services, configuration) => configuration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext(), writeToProviders: true);

        ConfigureServices(builder);

        var app = builder.Build();

        if (args is [var command, ..] && AdminCommands.IsKnown(command))
        {
            return await AdminCommands.RunAsync(command, args.ElementAtOrDefault(1), app.Services, app.Configuration).ConfigureAwait(false);
        }

        ConfigurePipeline(app);

        await app.RunAsync().ConfigureAwait(false);
        return 0;
    }

    private static void ConfigureServices(WebApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("ConnectionStrings:Postgres təyin edilməyib.");

        var services = builder.Services;
        services.AddInfrastructure(connectionString);
        services.AddAdmin();
        services.AddBookingStore();
        services.AddScoped<GetBookings>();
        services.AddScoped<AddressGuard>();
        services.AddScoped<AdminAccess>();
        services.AddScoped<AdminSetup>();
        services.AddScoped<UpdateSection>();
        services.AddScoped<UpdateTexts>();
        services.AddScoped<UpdateNotes>();
        services.AddScoped<UploadMedia>();
        services.AddScoped<ManualBlocks>();
        services.AddSingleton<PendingOpenings>();
        services.AddScoped<PreviewBlockImpact>();
        services.AddScoped<GetVisitStats>();
        services.AddScoped<GetVisitors>();
        services.AddSingleton<OwnerSightings>();
        services.AddScoped<ExcludeOwner>();

        var dataProtection = services.AddDataProtection().SetApplicationName("QubaGarden.Admin");
        if (builder.Configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
        {
            dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));
        }
        else if (!builder.Environment.IsDevelopment())
        {
            // Açarlar itsə, Authenticator işləməz olar.
            throw new InvalidOperationException("DataProtection:KeysPath təyin edilməyib.");
        }

        services.AddAuthentication(SessionAuthentication.Scheme)
            .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, SessionAuthentication>(
                SessionAuthentication.Scheme, configureOptions: null);

        // Unudulmuş ünvan açıq yox, bağlı olur.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder(SessionAuthentication.Scheme).RequireAuthenticatedUser().Build());

        services.AddAdminRateLimits();
        services.AddProblemDetails();
        services.AddExceptionHandler<RequestExceptionHandler>();
        services.ConfigureHttpJsonOptions(json =>
            json.SerializerOptions.Converters.Add(new JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy.CamelCase, allowIntegerValues: false)));

        // Yalnız eyni serverdəki nginx-in dediyi ünvana inanılır (susmaya görə loopback).
        services.Configure<ForwardedHeadersOptions>(options =>
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);
    }

    private static void ConfigurePipeline(WebApplication app)
    {
        var media = app.Services.GetRequiredService<IOptions<MediaOptions>>().Value;

        app.UseForwardedHeaders();
        app.UseEntryKey();
        app.UseExceptionHandler();
        app.UseBlockedAddresses();
        app.UseSecurityHeaders();
        app.UseSerilogRequestLogging();

        app.UseDefaultFiles();
        app.UseStaticFiles();
        app.UseStaticFiles(new StaticFileOptions
        {
            RequestPath = "/media",
            FileProvider = new PhysicalFileProvider(Directory.CreateDirectory(media.LocalPath).FullName),
        });

        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();

        var api = app.MapGroup("/api/v1").AddEndpointFilter<SameSiteFilter>().AddEndpointFilter<OwnerVisitFilter>();
        api.MapAccess();
        api.MapContent();
        api.MapTexts();
        api.MapAssistant();
        api.MapCalendar();
        api.MapBookings();
        api.MapHistory();
        api.MapStats();

        app.MapFallback("/api/{**path}", () => Results.NotFound()).AllowAnonymous();
        app.MapFallbackToFile("index.html").AllowAnonymous();
    }
}
