using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Calendar;

namespace QubaGarden.Application.Abstractions;

/// <summary>Yalnız əl ilə qoyulmuş blokları dəyişir. Platforma blokuna toxunsa istisna atır.</summary>
public interface IManualBlockWriter
{
    Task ApplyAsync(
        IReadOnlyList<CalendarBlock> toAdd,
        IReadOnlyList<CalendarBlock> toRemove,
        AuditEntry audit,
        CancellationToken cancellationToken);
}
