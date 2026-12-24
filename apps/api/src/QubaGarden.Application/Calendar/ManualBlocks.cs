using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Calendar;

/// <summary>Günləri əl ilə bağlayır və açır. Platformadan gələn rezervasiyaya toxunmur.</summary>
public sealed class ManualBlocks(IBlockReader reader, IManualBlockWriter writer, TimeProvider timeProvider)
{
    public const int MaxNights = 365;

    /// <summary>Bakı vaxtı: yay saatı yoxdur, ona görə fərq sabitdir.</summary>
    private static readonly TimeSpan BakuOffset = TimeSpan.FromHours(4);

    /// <summary>Aralığın hələ əl ilə bağlanmamış günlərini bağlayır. <c>false</c> — hamısı onsuz da bağlıdır.</summary>
    public async Task<bool> CloseAsync(
        UnitId unit, DateRange range, string? note, bool longRangeConfirmed, string actor,
        CancellationToken cancellationToken = default)
    {
        Validate(range, longRangeConfirmed);

        var manual = await GetManualAsync(unit, range, cancellationToken).ConfigureAwait(false);
        var now = timeProvider.GetUtcNow();

        var added = DateRanges.Subtract(range, manual.Select(block => block.Range))
            .Select(part => CalendarBlock.CreateManual(unit, part, actor, now, note))
            .ToList();

        if (added.Count == 0)
        {
            return false;
        }

        var audit = AuditEntry.Record("block.created", actor, $"Manual {range}", now, unit);
        await writer.ApplyAsync(added, [], audit, cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    /// Aralıqdan əl ilə qoyulmuş bağlanmanı götürür; blokun aralıqdan kənar hissəsi qalır.
    /// <c>false</c> — bu bölmədə əl ilə bağlanmış gün yoxdur.
    /// </summary>
    public async Task<bool> OpenAsync(
        UnitId unit, DateRange range, bool longRangeConfirmed, string actor,
        CancellationToken cancellationToken = default)
    {
        Validate(range, longRangeConfirmed);

        var manual = await GetManualAsync(unit, range, cancellationToken).ConfigureAwait(false);

        if (manual.Count == 0)
        {
            return false;
        }

        var rest = manual
            .SelectMany(block => DateRanges.Subtract(block.Range, [range])
                .Select(part => CalendarBlock.CreateManual(unit, part, block.CreatedBy, block.CreatedAt, block.Note)))
            .ToList();

        var audit = AuditEntry.Record("block.removed", actor, $"Manual {range}", timeProvider.GetUtcNow(), unit);
        await writer.ApplyAsync(rest, manual, audit, cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    /// Açmazdan əvvəl yoxlayır. <c>null</c> — açılası gün yoxdur; <c>true</c> — günlər saytda artıq bağlıdır,
    /// açılma gözləməlidir; <c>false</c> — bağlanma hələ heç yerə çıxmayıb, dərhal götürülə bilər.
    /// </summary>
    public async Task<bool?> NeedsHoldAsync(
        UnitId unit, DateRange range, bool longRangeConfirmed, CancellationToken cancellationToken = default)
    {
        Validate(range, longRangeConfirmed);

        var manual = await GetManualAsync(unit, range, cancellationToken).ConfigureAwait(false);
        var now = timeProvider.GetUtcNow();
        return manual.Count == 0 ? null : manual.Any(block => block.IsPublished(now));
    }

    /// <summary>
    /// Hələ gözləmədə olan bağlanmanı geri alır; əvvəldən bağlı günlərə toxunmur.
    /// <c>false</c> — gözləyən yoxdur.
    /// </summary>
    public async Task<bool> UndoCloseAsync(UnitId unit, DateRange range, string actor, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var waiting = (await GetManualAsync(unit, range, cancellationToken).ConfigureAwait(false))
            .Where(block => !block.IsPublished(now))
            .ToList();

        if (waiting.Count == 0)
        {
            return false;
        }

        await writer.ApplyAsync([], waiting, AuditEntry.Record("block.undone", actor, $"Manual {range}", now, unit), cancellationToken)
            .ConfigureAwait(false);
        return true;
    }

    private void Validate(DateRange range, bool longRangeConfirmed)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().ToOffset(BakuOffset).DateTime);

        if (range.Start < today)
        {
            throw new DomainException("Keçmiş günləri dəyişmək olmaz.");
        }

        if (range.Nights > MaxNights)
        {
            throw new DomainException($"Bir dəfəyə ən çox {MaxNights} gecə seçilə bilər.");
        }

        if (range.Nights > BlockImpact.ApprovalThresholdNights && !longRangeConfirmed)
        {
            throw new DomainException($"{BlockImpact.ApprovalThresholdNights} gecədən uzun aralıq ayrıca təsdiq tələb edir.");
        }
    }

    private async Task<IReadOnlyList<CalendarBlock>> GetManualAsync(
        UnitId unit, DateRange range, CancellationToken cancellationToken)
    {
        var blocks = await reader.GetBlocksAsync([unit], range, cancellationToken).ConfigureAwait(false);
        return [.. blocks.Where(block => block.Source == BlockSource.Manual)];
    }
}
