using QubaGarden.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<SyncWorker>();

var host = builder.Build();
await host.RunAsync().ConfigureAwait(false);
