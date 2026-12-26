using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Common;

namespace QubaGarden.Application.Abstractions;

/// <summary>Bir elanın uğurlu çəkilişindən sonra bazaya yazılacaqlar.</summary>
/// <param name="ListingId">Oxunmuş elan.</param>
/// <param name="ToAdd">Yeni bloklar.</param>
/// <param name="ToRemove">Silinəcək bloklar — yalnız təsdiqlənmiş ləğvlər.</param>
/// <param name="Audit">Hər dəyişiklik üçün jurnal yazısı.</param>
/// <param name="At">Çəkiliş vaxtı.</param>
public sealed record ListingSync(
    Guid ListingId,
    IReadOnlyList<CalendarBlock> ToAdd,
    IReadOnlyList<CalendarBlock> ToRemove,
    IReadOnlyList<AuditEntry> Audit,
    DateTimeOffset At)
{
    /// <summary>Platformanın bağlı göstərdiyi digər günlər; əvvəlkiləri tam əvəz edir.</summary>
    public IReadOnlyList<DateRange> Closures { get; init; } = [];
}

/// <summary>Sinxronizasiyanın nəticəsini yazır.</summary>
/// <remarks>
/// Oxumadan ayrıdır (ISP): ixrac ünvanı bu interfeysi almır, ona görə blok yaza bilməz.
/// </remarks>
public interface ISyncWriter
{
    /// <summary>Bloklar, jurnal və elanın vaxtı bir yerdə yazılır — ya hamısı, ya heç biri.</summary>
    Task ApplyAsync(ListingSync sync, CancellationToken cancellationToken);

    /// <summary>Uğursuz çəkilişi qeyd edir. Bloklara toxunmur.</summary>
    Task RecordFailureAsync(Guid listingId, string reason, CancellationToken cancellationToken);
}
