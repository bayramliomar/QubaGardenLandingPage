using Microsoft.EntityFrameworkCore;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Bookings;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Infrastructure.Persistence.Repositories;

internal sealed class BookingStore(QubaGardenDbContext context) : IBookingStore, IDiscountStore
{
    /// <summary>Rezervasiya növbəsinin nömrəsi: API və bot ayrı proqramlardır, növbəni baza saxlayır.</summary>
    private const long TurnKey = 20261229;

    public Task<T> InTurnAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken) =>
        context.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            // Təkrar cəhd yarımçıq qalmış dəyişikliyi yenidən yazmasın.
            context.ChangeTracker.Clear();
            var transaction = await context.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (transaction.ConfigureAwait(false))
            {
                await context.Database.ExecuteSqlAsync($"select pg_advisory_xact_lock({TurnKey})", cancellationToken).ConfigureAwait(false);
                var result = await action().ConfigureAwait(false);
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return result;
            }
        });

    public Task<Booking?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        context.Bookings.SingleOrDefaultAsync(b => b.Id == id, cancellationToken);

    public Task<Booking?> FindAsync(int number, CancellationToken cancellationToken) =>
        context.Bookings.SingleOrDefaultAsync(b => b.Number == number, cancellationToken);

    public async Task<IReadOnlyList<Booking>> GetWaitingAsync(DateRange range, DateTimeOffset now, CancellationToken cancellationToken) =>
        await context.Bookings.AsNoTracking()
            .Where(b => b.ConfirmedAt == null && b.ExpiresAt > now && b.Range.Start < range.End && b.Range.End > range.Start)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    public async Task<IReadOnlyList<Booking>> GetChangedAsync(DateTimeOffset after, DateTimeOffset until, CancellationToken cancellationToken) =>
        await context.Bookings.AsNoTracking()
            .Where(b => (b.CreatedAt > after && b.CreatedAt <= until)
                || (b.SaidPaidAt > after && b.SaidPaidAt <= until)
                || (b.ConfirmedAt == null && b.ExpiresAt > after && b.ExpiresAt <= until))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    public async Task<IReadOnlyList<Booking>> GetConfirmedAsync(CancellationToken cancellationToken) =>
        await context.Bookings.AsNoTracking()
            .Where(b => b.ConfirmedAt != null)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    public Task<bool> HasBlockAsync(IReadOnlyCollection<UnitId> units, DateRange range, CancellationToken cancellationToken) =>
        context.Blocks.AnyAsync(b => units.Contains(b.Unit) && b.Range.Start < range.End && b.Range.End > range.Start, cancellationToken);

    public void Add(Booking booking) => context.Bookings.Add(booking);

    public void Close(CalendarBlock block, AuditEntry audit)
    {
        context.Blocks.Add(block);
        context.AuditLog.Add(audit);
    }

    public Task SaveAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);

    public Task DeleteUnconfirmedAsync(DateTimeOffset createdBefore, CancellationToken cancellationToken) =>
        context.Bookings.Where(b => b.ConfirmedAt == null && b.CreatedAt < createdBefore).ExecuteDeleteAsync(cancellationToken);

    async Task<IReadOnlyList<DiscountRequest>> IDiscountStore.GetAsync(Guid conversationId, CancellationToken cancellationToken) =>
        await context.DiscountRequests.AsNoTracking()
            .Where(r => r.ConversationId == conversationId)
            .OrderBy(r => r.Number)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    async Task<IReadOnlyList<DiscountRequest>> IDiscountStore.GetAskedAsync(
        DateTimeOffset after, DateTimeOffset until, CancellationToken cancellationToken) =>
        await context.DiscountRequests.AsNoTracking()
            .Where(r => r.CreatedAt > after && r.CreatedAt <= until)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    Task<DiscountRequest?> IDiscountStore.FindAsync(int number, CancellationToken cancellationToken) =>
        context.DiscountRequests.SingleOrDefaultAsync(r => r.Number == number, cancellationToken);

    void IDiscountStore.Add(DiscountRequest request) => context.DiscountRequests.Add(request);
}
