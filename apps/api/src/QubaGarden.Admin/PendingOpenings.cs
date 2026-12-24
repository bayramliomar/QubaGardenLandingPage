using QubaGarden.Application.Calendar;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Admin;

/// <summary>
/// Günlərin açılması <see cref="ChangeHold.Delay"/> qədər gözləyir. Yaddaşdadır: proqram bu arada
/// yenidən başlasa, günlər bağlı qalır — təhlükəsiz tərəf budur.
/// </summary>
internal sealed partial class PendingOpenings(
    IServiceScopeFactory scopeFactory, TimeProvider timeProvider, ILogger<PendingOpenings> logger) : IDisposable
{
    private sealed record Entry(UnitId Unit, DateRange Range, bool Confirmed, string Actor, CancellationTokenSource Cancellation);

    private readonly Lock _lock = new();

    private readonly List<Entry> _entries = [];

    public void Schedule(UnitId unit, DateRange range, bool confirmed, string actor)
    {
        var entry = new Entry(unit, range, confirmed, actor, new CancellationTokenSource());
        lock (_lock)
        {
            _entries.Add(entry);
        }

        _ = RunAsync(entry, entry.Cancellation.Token);
    }

    /// <summary>Aralığa toxunan gözləyən açılmaları ləğv edir. <c>false</c> — gözləyən yoxdur.</summary>
    public bool Cancel(UnitId unit, DateRange range)
    {
        List<Entry> cancelled;
        lock (_lock)
        {
            cancelled = [.. _entries.Where(entry => entry.Unit == unit && entry.Range.Overlaps(range))];
            _entries.RemoveAll(cancelled.Contains);
        }

        foreach (var entry in cancelled)
        {
            entry.Cancellation.Cancel();
            entry.Cancellation.Dispose();
        }

        return cancelled.Count > 0;
    }

    public void Dispose()
    {
        lock (_lock)
        {
            foreach (var entry in _entries)
            {
                entry.Cancellation.Cancel();
                entry.Cancellation.Dispose();
            }

            _entries.Clear();
        }
    }

    private async Task RunAsync(Entry entry, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(ChangeHold.Delay, timeProvider, cancellationToken).ConfigureAwait(false);

            lock (_lock)
            {
                // Ləğv və açılma eyni ana düşsə, ləğv qalib gəlir.
                if (!_entries.Remove(entry))
                {
                    return;
                }
            }

            entry.Cancellation.Dispose();

            var scope = scopeFactory.CreateAsyncScope();
            await using (scope.ConfigureAwait(false))
            {
                await scope.ServiceProvider.GetRequiredService<ManualBlocks>()
                    .OpenAsync(entry.Unit, entry.Range, entry.Confirmed, entry.Actor, CancellationToken.None)
                    .ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            LogNotOpened(logger, error);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Günlər açılmadı, bağlı qalır")]
    private static partial void LogNotOpened(ILogger logger, Exception error);
}
