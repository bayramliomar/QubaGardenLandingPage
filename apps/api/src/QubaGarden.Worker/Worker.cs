namespace QubaGarden.Worker;

/// <summary>
/// Kanal təqvimlərini dövri olaraq çəkən fon xidməti.
/// ARCHITECTURE.md §7.3 — hazırda skelet; məntiq Mərhələ 4-də əlavə olunur.
/// </summary>
internal sealed partial class SyncWorker(ILogger<SyncWorker> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        LogStarted(logger, PollInterval);

        using var timer = new PeriodicTimer(PollInterval);

        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
        {
            // Mərhələ 4: ImportChannelFeed use case burada çağırılır.
            // Qayda: feed çəkilişi uğursuz olarsa HEÇ NƏ silinmir (SECURITY.md §9).
            LogTick(logger, DateTimeOffset.UtcNow);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Sync worker başladı. İnterval: {Interval}")]
    private static partial void LogStarted(ILogger logger, TimeSpan interval);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Sync tiki: {Timestamp}")]
    private static partial void LogTick(ILogger logger, DateTimeOffset timestamp);
}
