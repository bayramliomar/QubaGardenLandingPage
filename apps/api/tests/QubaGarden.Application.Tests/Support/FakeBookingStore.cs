using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Bookings;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Tests.Support;

/// <summary>Bazasız istəklər. Nömrəni bazanın verdiyi kimi verir.</summary>
internal sealed class FakeBookingStore : IBookingStore, IDiscountStore, IDisposable
{
    private readonly SemaphoreSlim _turn = new(1);

    public List<Booking> Bookings { get; } = [];

    public List<DiscountRequest> Discounts { get; } = [];

    public List<CalendarBlock> Blocks { get; } = [];

    public List<AuditEntry> Audits { get; } = [];

    public DateTimeOffset? DeletedBefore { get; private set; }

    public async Task<T> InTurnAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken)
    {
        await _turn.WaitAsync(cancellationToken);
        try
        {
            return await action();
        }
        finally
        {
            _turn.Release();
        }
    }

    public Task<Booking?> FindAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Bookings.SingleOrDefault(b => b.Id == id));

    public Task<Booking?> FindAsync(int number, CancellationToken cancellationToken) =>
        Task.FromResult(Bookings.SingleOrDefault(b => b.Number == number));

    public Task<IReadOnlyList<Booking>> GetWaitingAsync(DateRange range, DateTimeOffset now, CancellationToken cancellationToken) =>
        Of(Bookings.Where(b => b.StatusAt(now) == BookingStatus.Waiting && b.Range.Overlaps(range)));

    public Task<IReadOnlyList<Booking>> GetChangedAsync(DateTimeOffset after, DateTimeOffset until, CancellationToken cancellationToken) =>
        Of(Bookings.Where(b => new[] { b.CreatedAt, b.SaidPaidAt, b.ConfirmedAt is null ? b.ExpiresAt : null }.Any(at => at > after && at <= until)));

    public Task<IReadOnlyList<Booking>> GetConfirmedAsync(CancellationToken cancellationToken) => Of(Bookings.Where(b => b.ConfirmedAt is not null));

    public Task<bool> HasBlockAsync(IReadOnlyCollection<UnitId> units, DateRange range, CancellationToken cancellationToken) =>
        Task.FromResult(Blocks.Any(b => units.Contains(b.Unit) && b.Range.Overlaps(range)));

    public void Add(Booking booking)
    {
        typeof(Booking).GetProperty(nameof(Booking.Number))!.SetValue(booking, 1001 + Bookings.Count);
        Bookings.Add(booking);
    }

    public void Close(CalendarBlock block, AuditEntry audit)
    {
        Blocks.Add(block);
        Audits.Add(audit);
    }

    public Task SaveAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task DeleteUnconfirmedAsync(DateTimeOffset createdBefore, CancellationToken cancellationToken)
    {
        DeletedBefore = createdBefore;
        return Task.CompletedTask;
    }

    Task<IReadOnlyList<DiscountRequest>> IDiscountStore.GetAsync(Guid conversationId, CancellationToken cancellationToken) =>
        Of(Discounts.Where(r => r.ConversationId == conversationId));

    Task<IReadOnlyList<DiscountRequest>> IDiscountStore.GetAskedAsync(DateTimeOffset after, DateTimeOffset until, CancellationToken cancellationToken) =>
        Of(Discounts.Where(r => r.CreatedAt > after && r.CreatedAt <= until));

    Task<DiscountRequest?> IDiscountStore.FindAsync(int number, CancellationToken cancellationToken) =>
        Task.FromResult(Discounts.SingleOrDefault(r => r.Number == number));

    public void Add(DiscountRequest request)
    {
        typeof(DiscountRequest).GetProperty(nameof(DiscountRequest.Number))!.SetValue(request, 1 + Discounts.Count);
        Discounts.Add(request);
    }

    public void Dispose() => _turn.Dispose();

    private static Task<IReadOnlyList<T>> Of<T>(IEnumerable<T> items) => Task.FromResult<IReadOnlyList<T>>([.. items]);
}
