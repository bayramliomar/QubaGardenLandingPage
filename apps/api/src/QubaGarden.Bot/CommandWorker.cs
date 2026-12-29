using System.Collections.Concurrent;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Admin;
using QubaGarden.Application.Alerts;
using QubaGarden.Application.Bookings;
using QubaGarden.Application.Visits;

namespace QubaGarden.Bot;

/// <summary>Sahibkarın yazdıqlarına cavab verir. Başqasına heç nə göndərmir.</summary>
public sealed partial class CommandWorker(
    IBotMessenger messenger, IServiceScopeFactory scopeFactory, BotOptions options, TimeProvider timeProvider, ILogger<CommandWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(25);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan CleanupTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Bot sönülü ikən yazılan köhnə əmr linki gözlənilməz anda göndərməməlidir.</summary>
    private static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(2);

    private const int MaxListed = 30;

    private readonly ConcurrentDictionary<long, Task> _linkMessages = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await HideCommandsAsync(stoppingToken).ConfigureAwait(false);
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

    /// <summary>Əvvəlki "/" əmrlərinin siyahısını Telegram-dan silir: yerində düymələr var. Alınmasa, bot işləməyə davam edir.</summary>
    private async Task HideCommandsAsync(CancellationToken stoppingToken)
    {
        try
        {
            await messenger.SetCommandsAsync(options.OwnerId, [], stoppingToken).ConfigureAwait(false);
        }
        catch (BotMessengerException error)
        {
            LogNoMenu(logger, error.Message);
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken).ConfigureAwait(false);
        await Task.WhenAll(_linkMessages.Values).ConfigureAwait(false);
    }

    private async Task HandleAsync(IncomingMessage message, CancellationToken stoppingToken)
    {
        if (message.SenderId != options.OwnerId || !message.IsPrivate)
        {
            return;
        }

        if (message.ButtonId is { } buttonId)
        {
            await AcknowledgeAsync(buttonId, stoppingToken).ConfigureAwait(false);
        }
        else if (timeProvider.GetUtcNow() - message.SentAt > MaxAge)
        {
            // Mesajın altındakı düymənin basıldığı vaxt bilinmir, amma o yalnız qərardır: gec gəlsə də keçərlidir.
            return;
        }

        var text = BotMenu.CommandOf(message.Text.Trim());

        switch (text)
        {
            case "/link":
                await SendLinkAsync(stoppingToken).ConfigureAwait(false);
                break;
            case "/status":
                await messenger.SendAsync(options.OwnerId, await DescribeStatusAsync(stoppingToken).ConfigureAwait(false), stoppingToken)
                    .ConfigureAwait(false);
                break;
            case "/stats":
                await ReplyAsync<VisitReports>((reports, token) => reports.DescribeNowAsync(token), stoppingToken).ConfigureAwait(false);
                break;
            case "/visitors":
                await ReplyAsync<VisitReports>((reports, token) => reports.DescribeLatestAsync(token), stoppingToken).ConfigureAwait(false);
                break;
            case "/bookings":
                await ReplyAsync<GetBookings>(async (bookings, token) => ManageBookings.DescribeList(await bookings.ExecuteAsync(token).ConfigureAwait(false)), stoppingToken).ConfigureAwait(false);
                break;
            case "/income":
                await ReplyAsync<GetBookings>(async (bookings, token) => ManageBookings.DescribeIncome(await bookings.ExecuteAsync(token).ConfigureAwait(false)), stoppingToken).ConfigureAwait(false);
                break;
            case "/blocked":
                await ReplyWithButtonsAsync<AddressGuard>(DescribeBlockedAsync, stoppingToken).ConfigureAwait(false);
                break;
            case var _ when AddressGuard.IsUnblockCommand(text):
                await ReplyAsync<AddressGuard>((guard, token) => UnblockAsync(guard, text, token), stoppingToken).ConfigureAwait(false);
                break;
            case var _ when ManageBookings.IsDecision(text):
                await ReplyAsync<ManageBookings>(
                    async (bookings, token) => await bookings.ExecuteAsync(text, token).ConfigureAwait(false) ?? BotMenu.Help, stoppingToken).ConfigureAwait(false);
                break;
            default:
                await messenger.SendMenuAsync(options.OwnerId, BotMenu.Help, BotMenu.Labels, stoppingToken).ConfigureAwait(false);
                break;
        }
    }

    /// <summary>Telegram köhnə basılmanı qəbul etmir: qərar yenə icra olunur.</summary>
    private async Task AcknowledgeAsync(string buttonId, CancellationToken stoppingToken)
    {
        try
        {
            await messenger.AcknowledgeAsync(buttonId, stoppingToken).ConfigureAwait(false);
        }
        catch (BotMessengerException error)
        {
            LogNotAcknowledged(logger, error.Message);
        }
    }

    /// <summary>Baza cavab verməyəndə bot dayanmamalı və sahibkar cavabsız qalmamalıdır.</summary>
    private Task ReplyAsync<T>(Func<T, CancellationToken, Task<string>> action, CancellationToken stoppingToken)
        where T : notnull =>
        ReplyWithButtonsAsync<T>(async (service, token) => new BotMessage(await action(service, token).ConfigureAwait(false)), stoppingToken);

    private async Task ReplyWithButtonsAsync<T>(Func<T, CancellationToken, Task<BotMessage>> action, CancellationToken stoppingToken)
        where T : notnull
    {
        BotMessage reply;
        var scope = scopeFactory.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            try
            {
                reply = await action(scope.ServiceProvider.GetRequiredService<T>(), stoppingToken).ConfigureAwait(false);
            }
            catch (Exception error) when (error is not OperationCanceledException and not OutOfMemoryException)
            {
                LogNoStatus(logger, error);
                reply = new BotMessage("🛑 Alınmadı: baza cavab vermir.");
            }
        }

        if (reply.Buttons.Count > 0)
        {
            await messenger.SendAsync(options.OwnerId, reply.Text, reply.Buttons, stoppingToken).ConfigureAwait(false);
        }
        else
        {
            await messenger.SendAsync(options.OwnerId, reply.Text, stoppingToken).ConfigureAwait(false);
        }
    }

    private static async Task<BotMessage> DescribeBlockedAsync(AddressGuard guard, CancellationToken stoppingToken)
    {
        var blocked = await guard.GetBlockedAsync(stoppingToken).ConfigureAwait(false);

        if (blocked.Count == 0)
        {
            return new BotMessage("✅ Bloklu internet ünvanı yoxdur.");
        }

        // Telegram uzun mesajı qəbul etmir.
        var listed = blocked.Take(MaxListed).ToList();
        var list = string.Join('\n', listed.Select(item => $"{item.Address} — {BakuTime.Format(item.Since)}"));
        return new BotMessage(
            $"⛔ Bloklu ünvanlar: {blocked.Count}. Açmaq üçün düyməni basın.\n\n{list}"
                + (blocked.Count > MaxListed ? $"\n\nYalnız son {MaxListed} ünvan göstərilir." : string.Empty),
            [.. listed.Select(item => AddressGuard.ButtonFor(item.Address))]);
    }

    private static async Task<string> UnblockAsync(AddressGuard guard, string text, CancellationToken stoppingToken)
    {
        if (AddressGuard.ParseCommand(text) is not { } address)
        {
            return "Ünvan oxunmadı. \"⛔ Bloklu ünvanlar\" düyməsini basın.";
        }

        return await guard.UnblockAsync(address, "telegram", stoppingToken).ConfigureAwait(false)
            ? $"✅ {address} blokdan çıxdı."
            : $"{address} bloklu deyil.";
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "Köhnə əmrlər siyahısı silinmədi: {Error}")]
    private static partial void LogNoMenu(ILogger logger, string error);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Düymə təsdiqlənmədi: {Error}")]
    private static partial void LogNotAcknowledged(ILogger logger, string error);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Mesajlar alınmadı: {Error}")]
    private static partial void LogFailed(ILogger logger, string error);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Link mesajı silinmədi: {Error}")]
    private static partial void LogNotDeleted(ILogger logger, string error);
}
