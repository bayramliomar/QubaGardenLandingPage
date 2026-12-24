using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Import;

/// <summary>Hər elan üçün ardıcıl uğursuz dövrələri sayır.</summary>
/// <remarks>
/// Yaddaşdadır: shadow rejim bazaya yazmır, ona görə proqram yenidən başlayanda sıfırlanır.
/// </remarks>
public sealed class FailureTracker
{
    /// <summary>Bu qədər ardıcıl uğursuz dövrədən sonra xəbərdarlıq verilir (ARCHITECTURE §7.3).</summary>
    public const int WarningThreshold = 3;

    private readonly Dictionary<(Channel Channel, UnitId Unit), int> _failures = [];

    /// <summary>Nəticəni qeyd edir və cari ardıcıl uğursuzluq sayını qaytarır.</summary>
    public int Record(ImportOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);

        var key = (outcome.Channel, outcome.Unit);
        var count = outcome.Succeeded ? 0 : _failures.GetValueOrDefault(key) + 1;
        _failures[key] = count;

        return count;
    }
}
