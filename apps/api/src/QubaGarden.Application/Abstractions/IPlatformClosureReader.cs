using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Abstractions;

/// <summary>Platformanın bağlı göstərdiyi, rezervasiyası məlum olmayan günlər.</summary>
public sealed record ClosedByPlatform(Channel Channel, UnitId Unit, DateRange Range);

/// <summary><see cref="PlatformClosure"/> günlərini oxuyur.</summary>
/// <remarks>Bloklardan ayrıdır (ISP): ixrac kodu bu interfeysi almır, ona görə bu günləri platformalara göndərə bilməz.</remarks>
public interface IPlatformClosureReader
{
    /// <summary>Pəncərəyə toxunan aralıqlar, aktiv elanlar üzrə.</summary>
    Task<IReadOnlyList<ClosedByPlatform>> GetAsync(DateRange window, CancellationToken cancellationToken);
}
