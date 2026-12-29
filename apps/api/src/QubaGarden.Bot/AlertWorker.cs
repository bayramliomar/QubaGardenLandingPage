using System.Text.Json;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Alerts;
using QubaGarden.Application.Bookings;
using QubaGarden.Application.Visits;

namespace QubaGarden.Bot;

/// <summary>Hər 30 saniyədən bir yoxlayır və yeni xəbəri göndərir.</summary>
public sealed partial class AlertWorker(
    IServiceScopeFactory scopeFactory, IBotMessenger messenger, BotOptions options, TimeProvider timeProvider,
    ServiceAlerts serviceAlerts, SendBackup sendBackup, ILogger<AlertWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, timeProvider);

        do
        {
            try
            {
                await CheckAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (BotMessengerException error)
            {
                // Vəziyyət yazılmayıb: xəbər növbəti yoxlamada yenidən göndərilir.
                LogNotSent(logger, error.Message);
            }
            catch (Exception error) when (error is not OperationCanceledException and not OutOfMemoryException)
            {
                // Xəta kimi yazılır və növbəti dövrədə özü də xəbər olur (məsələn, baza sönüb).
                LogFailed(logger, error);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
    }

    public async Task CheckAsync(CancellationToken cancellationToken)
    {
        await serviceAlerts
            .ExecuteAsync(text => messenger.SendAsync(options.OwnerId, text, cancellationToken), cancellationToken)
            .ConfigureAwait(false);

        var scope = scopeFactory.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var findAlerts = scope.ServiceProvider.GetRequiredService<FindAlerts>();
            var state = await LoadAsync(cancellationToken).ConfigureAwait(false) ?? findAlerts.Start();
            var (messages, next) = await findAlerts.ExecuteAsync(state, cancellationToken).ConfigureAwait(false);

            var (reports, reportedUntil) = await scope.ServiceProvider.GetRequiredService<VisitReports>()
                .FindDueAsync(state.ReportedUntil, cancellationToken).ConfigureAwait(false);

            foreach (var message in messages.Concat(reports))
            {
                await messenger.SendAsync(options.OwnerId, message, cancellationToken).ConfigureAwait(false);
            }

            next = next with { ReportedUntil = reportedUntil };
            await SaveAsync(next, cancellationToken).ConfigureAwait(false);

            var (bookings, bookingsToldUntil) = await scope.ServiceProvider.GetRequiredService<FindBookingNews>()
                .ExecuteAsync(next.BookingsToldUntil, cancellationToken).ConfigureAwait(false);

            foreach (var message in bookings)
            {
                await messenger.SendAsync(options.OwnerId, message, cancellationToken).ConfigureAwait(false);
            }

            next = next with { BookingsToldUntil = bookingsToldUntil };
            await SaveAsync(next, cancellationToken).ConfigureAwait(false);

            // Ayrıca saxlanılır: xatırlatma göndərilməsə, yuxarıdakı xəbərlər təkrarlanmır.
            var (reminder, remindedUntil) = await scope.ServiceProvider.GetRequiredService<RemindRefresh>()
                .ExecuteAsync(next.RemindedUntil, cancellationToken).ConfigureAwait(false);

            if (reminder is not null)
            {
                await messenger.SendAsync(options.OwnerId, reminder.Text, reminder.Buttons, cancellationToken).ConfigureAwait(false);
            }

            next = next with { RemindedUntil = remindedUntil };
            await SaveAsync(next, cancellationToken).ConfigureAwait(false);

            // Ən sonda: fayl göndərilməsə də, yuxarıdakı xəbərlər təkrarlanmır.
            var backup = await sendBackup.ExecuteAsync(next.Backup, options.OwnerId, cancellationToken).ConfigureAwait(false);
            if (backup != next.Backup)
            {
                await SaveAsync(next with { Backup = backup }, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task<AlertState?> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(options.StatePath))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<AlertState>(
                await File.ReadAllTextAsync(options.StatePath, cancellationToken).ConfigureAwait(false));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task SaveAsync(AlertState state, CancellationToken cancellationToken)
    {
        // Yarımçıq yazılmış fayl köhnəsini əvəz etmir.
        var partial = options.StatePath + ".part";
        await File.WriteAllTextAsync(partial, JsonSerializer.Serialize(state), cancellationToken).ConfigureAwait(false);
        File.Move(partial, options.StatePath, overwrite: true);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Xəbər göndərilmədi: {Error}")]
    private static partial void LogNotSent(ILogger logger, string error);

    [LoggerMessage(Level = LogLevel.Error, Message = "Yoxlama alınmadı")]
    private static partial void LogFailed(ILogger logger, Exception error);
}
