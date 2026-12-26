using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;

namespace QubaGarden.Application.Import;

/// <summary>Hesablanmış planı bazaya yazır.</summary>
/// <remarks>Uğursuz çəkilişdə bloklara toxunmur — yalnız xətanı qeyd edir.</remarks>
public sealed class ApplyImport(ISyncWriter writer, RemovalGuard guard, TimeProvider timeProvider)
{
    public async Task<ImportOutcome> ExecuteAsync(
        ChannelListing listing,
        ImportOutcome outcome,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(listing);
        ArgumentNullException.ThrowIfNull(outcome);

        if (outcome.Plan is not { } plan)
        {
            await writer
                .RecordFailureAsync(listing.Id, outcome.Error ?? "naməlum xəta", cancellationToken)
                .ConfigureAwait(false);
            return outcome;
        }

        var now = timeProvider.GetUtcNow();
        var removals = guard.Decide(plan, DateOnly.FromDateTime(now.UtcDateTime));

        var added = plan.ToAdd
            .Select(e => CalendarBlock.CreateImported(plan.Unit, e.Range, plan.Channel, e.Uid, now))
            .ToList();

        List<AuditEntry> audit =
        [
            .. removals.Confirmed.Select(block => Audit("block.removed", block, now)),
            .. added.Select(block => Audit("block.created", block, now)),
        ];

        await writer
            .ApplyAsync(
                new ListingSync(listing.Id, added, removals.Confirmed, audit, now) { Closures = outcome.Closures },
                cancellationToken)
            .ConfigureAwait(false);

        guard.Forget(removals.Confirmed);

        return outcome with
        {
            Added = added.Count,
            Removed = removals.Confirmed.Count,
            PendingRemovals = removals.Pending,
            RemovalsHalted = removals.Halted,
        };
    }

    private static AuditEntry Audit(string action, CalendarBlock block, DateTimeOffset at) =>
        AuditEntry.Record(
            action,
            actor: block.CreatedBy,
            details: $"{block.Range.Start:yyyy-MM-dd}..{block.Range.End:yyyy-MM-dd}",
            at,
            block.Unit);
}
