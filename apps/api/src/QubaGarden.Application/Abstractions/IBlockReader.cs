using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Abstractions;

/// <summary>
/// Blokları oxuyur.
/// </summary>
/// <remarks>
/// Yazmadan ayrıdır (ISP): ixrac endpoint-i və saytın təqvimi yalnız oxuyur,
/// ona görə onlara yazma icazəsi verən interfeys ötürülmür.
/// </remarks>
public interface IBlockReader
{
    /// <summary>
    /// Verilən bölmələrin verilən pəncərəyə <b>toxunan</b> bütün bloklarını qaytarır.
    /// </summary>
    /// <remarks>
    /// Pəncərəyə qismən düşən bloklar da daxildir — 28 dekabrdan 3 yanvara qədər olan
    /// rezervasiya yanvar pəncərəsində görünməlidir, yoxsa 1–2 yanvar boş sayılar.
    /// </remarks>
    Task<IReadOnlyList<CalendarBlock>> GetBlocksAsync(
        IReadOnlyCollection<UnitId> units,
        DateRange window,
        CancellationToken cancellationToken);
}
