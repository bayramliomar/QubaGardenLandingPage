using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using QubaGarden.Api;
using QubaGarden.Application.Availability;
using QubaGarden.Application.Export;
using QubaGarden.Application.Visits;
using QubaGarden.Infrastructure;
using QubaGarden.Infrastructure.Content;
using QubaGarden.Infrastructure.Persistence;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Serilog — struktur log. Sirr log-lanmır (SECURITY.md §10).
// Konsola Serilog yazır; ikinci yol yalnız botun xəta qovluğudur.
builder.Logging.ClearProviders().AddErrorReports(builder.Configuration, "api");
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext(), writeToProviders: true);

// Məcburi konfiqurasiya — yoxdursa tez və aydın şəkildə dayanırıq.
var connectionString = builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:Postgres təyin edilməyib. Nümunə üçün appsettings.Development.json-a bax.");

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddCalendarExport();

// Serverdə hələ qurulmayıb. Onun ayarı olmasa da platformaların təqvimi işləməlidir.
var servesSiteContent = builder.Configuration.GetSection(MediaOptions.Section).Exists();
if (servesSiteContent)
{
    builder.Services.AddSiteContent();
    builder.Services.AddScoped<GetAvailability>();
    builder.Services.AddScoped<RecordVisit>();
    builder.Services.AddScoped<ForgetVisitors>();
    builder.Services.AddHostedService<VisitCleanup>();
    builder.Services.AddChat(builder.Configuration);
    builder.Services.AddBookings(builder.Configuration);
    builder.Services.AddOffers(builder.Configuration);
}

builder.Services.AddScoped<BuildChannelFeed>();
builder.Services.AddScoped<GetExportFeed>();

builder.Services.AddHealthChecks()
    .AddDbContextCheck<QubaGardenDbContext>(
        name: "postgres",
        failureStatus: HealthStatus.Unhealthy,
        tags: ["ready"]);

builder.Services.AddProblemDetails();

var app = builder.Build();

if (args is [IssueLinkCommand.Name, ..])
{
    return await IssueLinkCommand.RunAsync(app.Services, app.Configuration, args).ConfigureAwait(false);
}

app.UseSerilogRequestLogging();
app.UseExceptionHandler();

if (servesSiteContent)
{
    // Paneldən yüklənmiş şəkil və videolar.
    app.UseStaticFiles(new StaticFileOptions
    {
        RequestPath = "/media",
        FileProvider = new PhysicalFileProvider(
            Directory.CreateDirectory(app.Services.GetRequiredService<IOptions<MediaOptions>>().Value.LocalPath).FullName),
    });
    app.MapSiteContent();
    app.MapAvailability();
    app.MapVisits();
    app.UseRateLimiter();
    app.MapChat();
    app.MapBookings();
    app.MapOffers();
}

// Liveness — proses ayaqdadır. Asılılıqları yoxlamır, yoxsa DB düşəndə
// orkestrator konteyneri lazımsız yerə yenidən başladar.
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
});

// Readiness — trafik qəbul etməyə hazırdır, yəni DB də əlçatandır.
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
});

app.MapCalendarFeed();

await app.RunAsync().ConfigureAwait(false);
return 0;

/// <summary>İnteqrasiya testləri üçün görünən olmalıdır.</summary>
public partial class Program;
