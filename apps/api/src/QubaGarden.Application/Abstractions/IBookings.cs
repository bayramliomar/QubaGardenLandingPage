using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Bookings;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Abstractions;

/// <summary>Rezervasiya istəkləri — açıq API və bot.</summary>
public interface IBookingStore
{
    /// <summary>
    /// Eyni anda yalnız bir nəfər: iki qonaq eyni gecəni götürə bilməz. İş bitəndə hamısı birlikdə yazılır, xəta olsa heç nə yazılmır.
    /// </summary>
    Task<T> InTurnAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken);

    Task<Booking?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<Booking?> FindAsync(int number, CancellationToken cancellationToken);

    /// <summary>Günləri <paramref name="range"/>-ə toxunan və beh gözləyən istəklər.</summary>
    Task<IReadOnlyList<Booking>> GetWaitingAsync(DateRange range, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Bu aralıqda yazılan, "Göndərdim" basılan və ya vaxtı bitən istəklər.</summary>
    Task<IReadOnlyList<Booking>> GetChangedAsync(DateTimeOffset after, DateTimeOffset until, CancellationToken cancellationToken);

    Task<IReadOnlyList<Booking>> GetConfirmedAsync(CancellationToken cancellationToken);

    /// <summary>Təqvimdə bu günlərə toxunan blok varmı. Botun bazadakı icazəsi blokların qalan sütunlarını oxumağa çatmır.</summary>
    Task<bool> HasBlockAsync(IReadOnlyCollection<UnitId> units, DateRange range, CancellationToken cancellationToken);

    void Add(Booking booking);

    /// <summary>Təsdiqlənmiş rezervasiyanın günlərini bağlayır.</summary>
    void Close(CalendarBlock block, AuditEntry audit);

    Task SaveAsync(CancellationToken cancellationToken);

    Task DeleteUnconfirmedAsync(DateTimeOffset createdBefore, CancellationToken cancellationToken);
}

public interface IDiscountStore
{
    Task<IReadOnlyList<DiscountRequest>> GetAsync(Guid conversationId, CancellationToken cancellationToken);

    Task<IReadOnlyList<DiscountRequest>> GetAskedAsync(DateTimeOffset after, DateTimeOffset until, CancellationToken cancellationToken);

    Task<DiscountRequest?> FindAsync(int number, CancellationToken cancellationToken);

    void Add(DiscountRequest request);

    Task SaveAsync(CancellationToken cancellationToken);
}
