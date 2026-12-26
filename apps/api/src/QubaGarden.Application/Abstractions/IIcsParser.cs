using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Common;

namespace QubaGarden.Application.Abstractions;

/// <summary>iCal mətnini hadisələrə çevirir.</summary>
/// <remarks>
/// Çəkmədən ayrıdır (SRP): parse saf əməliyyatdır və şəbəkəsiz test olunur.
/// Pozuq mətndə istisna atır — yarımçıq parse nəticəsi qaytarmır.
/// </remarks>
public interface IIcsParser
{
    IReadOnlyList<ImportedEvent> Parse(string ics);

    /// <summary>Platformanın bağlı göstərdiyi, amma öz rezervasiyası olmayan günlər — birləşdirilmiş.</summary>
    IReadOnlyList<DateRange> ParseClosures(string ics);
}
