using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Domain.Calendar;

/// <summary>
/// Bir bölmənin bir platforma üçün ixrac təqvimini qurur.
/// </summary>
/// <remarks>
/// <para>
/// <b>Hədəf platforma öz bloklarını geri almır.</b> Bu olmasa "kabus blok" dövrəsi yaranır:
/// platforma öz rezervasiyasını bizdən geri idxal edir, rezervasiya ləğv olanda isə
/// bizim feed hələ də "dolu" deyir və gün əbədi bağlı qalır.
/// </para>
/// <code>
/// ExportFeed(unit, target) =
///       EffectiveOccupancy(unit)
///     ∖ { block : block.SourceChannel == target }
/// </code>
/// <para>
/// Süzgəc birləşdirmədən <b>əvvəl</b> tətbiq olunur — sonra tətbiq etmək mümkün deyil,
/// çünki birləşdirilmiş aralıq artıq mənbəyini itirir.
/// </para>
/// <para>
/// Əsaslandırma və alternativlər: ADR-0004.
/// </para>
/// </remarks>
public static class ExportFeedBuilder
{
    /// <summary>
    /// Hədəf platformaya göndəriləcək dolu aralıqlar — normal formada.
    /// </summary>
    /// <param name="unit">Hansı bölmənin feed-i.</param>
    /// <param name="target">Feed-i oxuyacaq platforma.</param>
    /// <param name="blocks">Nəzərə alınacaq bloklar — süzgəc daxildə tətbiq olunur.</param>
    public static IReadOnlyList<DateRange> Build(
        UnitId unit,
        Channel target,
        IEnumerable<CalendarBlock> blocks)
    {
        ArgumentNullException.ThrowIfNull(blocks);

        // Dərhal yoxlanılır: LINQ gecikmiş icra etdiyinə görə süzgəcin içində
        // yoxlama blok siyahısı boş olanda heç vaxt işləməzdi.
        var validated = ValidateTarget(target);

        var exported = OccupancyCalculator
            .OccupyingBlocks(unit, blocks)
            .Where(block => !block.OriginatesFrom(validated))
            .Select(block => block.Range);

        return DateRanges.Normalize(exported);
    }

    /// <summary>
    /// Platformanın feed-i ola bilərmi.
    /// </summary>
    /// <remarks>
    /// <see cref="Channel.Direct"/> platforma deyil — telefon və WhatsApp sifarişlərinin
    /// oxuyacağı təqvim yoxdur.
    /// </remarks>
    public static bool CanReceiveFeed(Channel channel) =>
        Enum.IsDefined(channel) && channel != Channel.Direct;

    private static Channel ValidateTarget(Channel target)
    {
        if (!Enum.IsDefined(target))
        {
            throw new DomainException($"Naməlum kanal: {(int)target}");
        }

        if (target == Channel.Direct)
        {
            throw new DomainException(
                $"{nameof(Channel.Direct)} feed oxumur — birbaşa sifarişlər üçün ixrac təqvimi yoxdur.");
        }

        return target;
    }
}
