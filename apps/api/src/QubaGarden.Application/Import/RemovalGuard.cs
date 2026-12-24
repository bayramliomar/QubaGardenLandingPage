using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Common;

namespace QubaGarden.Application.Import;

/// <summary>Bir dövrədə hansı blokların silinə biləcəyi.</summary>
/// <param name="Confirmed">Silinə bilər.</param>
/// <param name="Pending">Feed-də yoxdur, amma hələ təsdiqlənməyib.</param>
/// <param name="Halted">Çox gün birdən açılacaqdı — gün açan silmələr dayandırılıb.</param>
public sealed record RemovalDecision(IReadOnlyList<CalendarBlock> Confirmed, int Pending, bool Halted);

/// <summary>
/// Ləğvləri təsdiqləyir: gün yalnız platforma onu ardıcıl bir neçə dəfə boş göstərəndə açılır.
/// </summary>
/// <remarks>
/// Səhvən açılan gün ikiqat rezervasiya deməkdir, gec açılan gün isə bir neçə dəqiqə gözləmə.
/// Sayğac yaddaşdadır: proqram yenidən başlayanda sıfırlanır, yəni silmə yalnız gecikir.
/// </remarks>
public sealed class RemovalGuard
{
    /// <summary>Blok bu qədər ardıcıl uğurlu oxunuşda görünməməlidir.</summary>
    public const int ConfirmationReads = 3;

    /// <summary>Bir elanda birdən bundan çox rezervasiya ləğv olunursa, bu, ləğv yox, nasazlıqdır.</summary>
    public const int MaxRemovals = 5;

    private readonly Dictionary<Guid, int> _missing = [];

    public RemovalDecision Decide(ReconciliationPlan plan, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(plan);

        foreach (var block in plan.Unchanged)
        {
            _missing.Remove(block.Id);
        }

        var stillBusy = plan.ToAdd.Select(e => e.Range).Concat(plan.Unchanged.Select(b => b.Range)).ToList();
        var replacedUids = plan.ToAdd.Select(e => e.Uid).ToHashSet(StringComparer.Ordinal);

        var confirmed = new List<CalendarBlock>();
        var opening = new List<CalendarBlock>();
        var pending = 0;

        foreach (var block in plan.ToRemove)
        {
            // Bu silmələr ləğv deyil: tarix keçib, günlər yenə doludur, yaxud eyni rezervasiyanın
            // tarixi dəyişib və yenisi elə bu yazıda onun yerinə keçir.
            if (block.Range.End <= today
                || (block.ExternalUid is { } uid && replacedUids.Contains(uid))
                || stillBusy.Any(range => Covers(range, block.Range)))
            {
                confirmed.Add(block);
                continue;
            }

            var reads = _missing.GetValueOrDefault(block.Id) + 1;
            _missing[block.Id] = reads;

            if (reads >= ConfirmationReads)
            {
                opening.Add(block);
            }
            else
            {
                pending++;
            }
        }

        var halted = opening.Count > MaxRemovals;
        if (!halted)
        {
            confirmed.AddRange(opening);
        }

        return new RemovalDecision(confirmed, halted ? pending + opening.Count : pending, halted);
    }

    /// <summary>Silmə bazaya yazılandan sonra sayğaclar təmizlənir.</summary>
    public void Forget(IEnumerable<CalendarBlock> removed)
    {
        ArgumentNullException.ThrowIfNull(removed);

        foreach (var block in removed)
        {
            _missing.Remove(block.Id);
        }
    }

    private static bool Covers(DateRange outer, DateRange inner) =>
        outer.Start <= inner.Start && outer.End >= inner.End;
}
