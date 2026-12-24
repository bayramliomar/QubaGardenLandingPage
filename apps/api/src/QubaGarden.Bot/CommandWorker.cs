using System.Collections.Concurrent;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Alerts;

namespace QubaGarden.Bot;

/// <summary>Sahibkarın yazdıqlarına cavab verir. Başqasına heç nə göndərmir.</summary>
public sealed partial class CommandWorker(
    IBotMessenger messenger, IServiceScopeFactory scopeFactory, BotOptions options, TimeProvider timeProvider, ILogger<CommandWorker> logger) : BackgroundService
{
    private const string Help = "Əmrlər:\n/link — panelin gizli linki (60 saniyə sonra silinir)\n/status — nə işləyir, təqvimlər nə vaxt oxunub";

    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(25);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan CleanupTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Bot sönülü ikən yazılan köhnə əmr linki gözlənilməz anda göndərməməlidir.</summary>
    private static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(2);

    private readonly ConcurrentDictionary<long, Task> _linkMessages = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        long offset = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                foreach (var message in await messenger.ReceiveAsync(offset, Wait, stoppingToken).ConfigureAwait(false))
                {
                    offset = message.UpdateId + 1;
                    await HandleAsync(message, stoppingToken).ConfigureAwait(false);
                }
            }
            catch (BotMessengerException error)
            {
                LogFailed(logger, error.Message);
                await Task.Delay(RetryDelay, timeProvider, stoppingToken).ConfigureAwait(false);
            }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken).ConfigureAwait(false);
        await Task.WhenAll(_linkMessages.Values).ConfigureAwait(false);
    }

    private async Task HandleAsync(IncomingMessage message, CancellationToken stoppingToken)
    {
        if (message.SenderId != options.OwnerId || !message.IsPrivate || timeProvider.GetUtcNow() - message.SentAt > MaxAge)
        {
            return;
        }

        switch (message.Text.Trim())
        {
            case "/link":
                await SendLinkAsync(stoppingToken).ConfigureAwait(false);
                break;
            case "/status":
                await messenger.SendAsync(options.OwnerId, await DescribeStatusAsync(stoppingToken).ConfigureAwait(false), stoppingToken)
                    .ConfigureAwait(false);
                break;
            default:
                await messenger.SendAsync(options.OwnerId, Help, stoppingToken).ConfigureAwait(false);
                break;
        }
    }

    private async Task<string> DescribeStatusAsync(CancellationToken stoppingToken)
    {
        var scope = scopeFactory.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var services = await scope.ServiceProvider.GetRequiredService<ServiceAlerts>()
                .DescribeServicesAsync(stoppingToken).ConfigureAwait(false);
            string feeds;

            try
            {
                feeds = await scope.ServiceProvider.GetRequiredService<FindAlerts>()
                    .DescribeFeedsAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (Exception error) when (error is not OperationCanceledException and not OutOfMemoryException)
            {
                LogNoStatus(logger, error);
                feeds = "🛑 Baza cavab vermir.";
            }

            return $"{services}\n\nTəqvimlərin son oxunması:\n{feeds}";
        }
    }

    private async Task SendLinkAsync(CancellationToken stoppingToken)
    {
        var id = await messenger
            .SendAsync(
                options.OwnerId,
                $"{options.PanelLink}\n\nLinki Chrome-da açın. Bu mesaj {options.LinkLifetime.TotalSeconds:0} saniyə sonra silinəcək.",
                stoppingToken)
            .ConfigureAwait(false);
        _linkMessages[id] = DeleteLaterAsync(id, stoppingToken);
    }

    /// <summary>Vaxt bitəndə və ya bot dayananda silir.</summary>
    private async Task DeleteLaterAsync(long messageId, CancellationToken stoppingToken)
    {
        await Task.Delay(options.LinkLifetime, timeProvider, stoppingToken)
            .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        try
        {
            using var timeout = new CancellationTokenSource(CleanupTimeout, timeProvider);
            await messenger.DeleteAsync(options.OwnerId, messageId, timeout.Token).ConfigureAwait(false);
        }
        catch (Exception error) when (error is BotMessengerException or OperationCanceledException)
        {
            LogNotDeleted(logger, error.Message);
        }

        _linkMessages.TryRemove(messageId, out _);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Vəziyyət oxunmadı")]
    private static partial void LogNoStatus(ILogger logger, Exception error);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Mesajlar alınmadı: {Error}")]
    private static partial void LogFailed(ILogger logger, string error);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Link mesajı silinmədi: {Error}")]
    private static partial void LogNotDeleted(ILogger logger, string error);
}
