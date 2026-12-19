using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using QubaGarden.Infrastructure;
using QubaGarden.Infrastructure.Persistence;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Serilog — struktur log. Sirr log-lanmır (SECURITY.md §10).
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

// Məcburi konfiqurasiya — yoxdursa tez və aydın şəkildə dayanırıq.
var connectionString = builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:Postgres təyin edilməyib. Nümunə üçün appsettings.Development.json-a bax.");

builder.Services.AddInfrastructure(connectionString);

builder.Services.AddHealthChecks()
    .AddDbContextCheck<QubaGardenDbContext>(
        name: "postgres",
        failureStatus: HealthStatus.Unhealthy,
        tags: ["ready"]);

builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseSerilogRequestLogging();
app.UseExceptionHandler();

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

await app.RunAsync().ConfigureAwait(false);

/// <summary>İnteqrasiya testləri üçün görünən olmalıdır.</summary>
public partial class Program;
