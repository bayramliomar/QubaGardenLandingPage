using QubaGarden.Application.Import;
using QubaGarden.Infrastructure;
using QubaGarden.Worker;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:Postgres təyin edilməyib. Nümunə üçün appsettings.Development.json-a bax.");

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddCalendarFeeds();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ImportChannelFeed>();
builder.Services.AddScoped<ImportAllFeeds>();
builder.Services.AddHostedService<SyncWorker>();

var host = builder.Build();
await host.RunAsync().ConfigureAwait(false);
