using QubaGarden.Application.Import;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Units;

namespace QubaGarden.Worker;

/// <summary>
/// Kanal təqvimlərini dövri olaraq oxuyan fon xidməti (ARCHITECTURE.md §7.3).
/// </summary>
/// <remarks>
/// Rezervasiyaları yalnız öz bazamıza yazır, platformalara heç nə göndərmir —
/// onlar ixrac təqvimini özləri oxuyur.
/// </remarks>
internal sealed partial class SyncWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<SyncWorker> logger) : BackgroundService
{
    private static readonly TimeSpan DefaultInterval = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan MinimumInterval = TimeSpan.FromMinutes(1);

    private readonly FailureTracker _failures = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = configuration.GetValue("Sync:Interval", DefaultInterval);
        if (interval < MinimumInterval)
        {
            throw new InvalidOperationException(
                $"Sync:Interval ən azı {MinimumInterval} olmalıdır — tez-tez sorğu platformanın bizi bloklamasına səbəb olar.");
        }

        LogStarted(logger, interval);

        using var timer = new PeriodicTimer(interval);

        do
        {
            await RunCycleAsync(stoppingToken).ConfigureAwait(false);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
    }

    private async Task RunCycleAsync(CancellationToken stoppingToken)
    {
        try
        {
            var scope = scopeFactory.CreateAsyncScope();
            await using (scope.ConfigureAwait(false))
            {
                var importAll = scope.ServiceProvider.GetRequiredService<ImportAllFeeds>();

                foreach (var outcome in await importAll.ExecuteAsync(stoppingToken).ConfigureAwait(false))
                {
                    Report(outcome);
                }
            }
        }
        catch (Exception error) when (error is not OperationCanceledException and not OutOfMemoryException)
        {
            // Məsələn, baza əlçatmazdır. Xidmət dayanmır — növbəti dövrədə yenidən cəhd edir.
            LogCycleFailed(logger, error);
        }
    }

    private void Report(ImportOutcome outcome)
    {
        var failures = _failures.Record(outcome);

        if (outcome.Plan is { } plan)
        {
            LogRead(logger, outcome.Channel, outcome.Unit, outcome.EventsRead, outcome.Added, outcome.Removed, outcome.PendingRemovals);

            if (outcome.RemovalsHalted)
            {
                LogHalted(logger, outcome.Channel, outcome.Unit, outcome.PendingRemovals);
            }

            if (logger.IsEnabled(LogLevel.Debug))
            {
                var ranges = string.Join(" ", plan.ToAdd.Select(e => e.Range));
                LogRanges(logger, outcome.Channel, outcome.Unit, ranges);
            }

            return;
        }

        if (failures >= FailureTracker.WarningThreshold)
        {
            LogStale(logger, outcome.Channel, outcome.Unit, failures, outcome.Error);
        }
        else
        {
            LogFailed(logger, outcome.Channel, outcome.Unit, outcome.Error);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Sync başladı. İnterval: {Interval}")]
    private static partial void LogStarted(ILogger logger, TimeSpan interval);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Channel} / {Unit}: {EventsRead} rezervasiya oxundu, əlavə {Added}, silindi {Removed}, ləğv gözləyir {Pending}")]
    private static partial void LogRead(ILogger logger, Channel channel, UnitId unit, int eventsRead, int added, int removed, int pending);

    [LoggerMessage(Level = LogLevel.Error, Message = "{Channel} / {Unit}: {Pending} rezervasiya birdən yox oldu — günlər açılmadı, əl ilə yoxlanmalıdır")]
    private static partial void LogHalted(ILogger logger, Channel channel, UnitId unit, int pending);

    [LoggerMessage(Level = LogLevel.Debug, Message = "{Channel} / {Unit} aralıqlar: {Ranges}")]
    private static partial void LogRanges(ILogger logger, Channel channel, UnitId unit, string ranges);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Channel} / {Unit} oxunmadı, heç nə dəyişmir: {Error}")]
    private static partial void LogFailed(ILogger logger, Channel channel, UnitId unit, string? error);

    [LoggerMessage(Level = LogLevel.Error, Message = "{Channel} / {Unit} ardıcıl {Failures} dövrədir oxunmur — yeni rezervasiyalar görünmür: {Error}")]
    private static partial void LogStale(ILogger logger, Channel channel, UnitId unit, int failures, string? error);

    [LoggerMessage(Level = LogLevel.Error, Message = "Sync dövrəsi alınmadı, növbəti dövrədə təkrar olunacaq")]
    private static partial void LogCycleFailed(ILogger logger, Exception error);
}
