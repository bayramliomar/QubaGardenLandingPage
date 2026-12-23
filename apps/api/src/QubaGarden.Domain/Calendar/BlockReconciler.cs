using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Domain.Calendar;

/// <summary>
/// Feed-dəki hadisələri bazadakı bloklarla tutuşdurub nə dəyişməli olduğunu hesablayır.
/// </summary>
/// <remarks>
/// <para>
/// Saf funksiyadır — I/O yoxdur, heç nə yazmır. Yalnız <b>plan</b> qaytarır.
/// </para>
/// <para>
/// İki dəmir qayda:
/// </para>
/// <list type="number">
/// <item>
/// <b>Manual bloklara toxunulmur.</b> İnsanın bağladığı günü sinxronizasiya aça bilməz —
/// telefonla alınmış sifariş heç bir feed-də görünmür.
/// </item>
/// <item>
/// <b>Yalnız öz kanalının blokları.</b> Airbnb feed-i Booking bloklarını silə bilməz;
/// onların vəziyyətindən xəbəri yoxdur.
/// </item>
/// </list>
/// <para>
/// Uyğunlaşdırma <see cref="CalendarBlock.ExternalUid"/> ilə aparılır. Aralığı dəyişmiş
/// rezervasiya (qonaq tarixi uzadıb) köhnəsi silinib yenisi əlavə olunmaqla yenilənir —
/// belə olanda audit jurnalında dəyişiklik açıq görünür.
/// </para>
/// </remarks>
public static class BlockReconciler
{
    /// <summary>
    /// Bir elanın feed-i üçün plan qurur.
    /// </summary>
    /// <param name="unit">Elanın bölməsi.</param>
    /// <param name="channel">Elanın platforması.</param>
    /// <param name="existingBlocks">Bazadakı bloklar — süzgəc daxildə tətbiq olunur.</param>
    /// <param name="feedEvents">Feed-dən oxunmuş hadisələr.</param>
    public static ReconciliationPlan Plan(
        UnitId unit,
        Channel channel,
        IEnumerable<CalendarBlock> existingBlocks,
        IEnumerable<ImportedEvent> feedEvents)
    {
        ArgumentNullException.ThrowIfNull(existingBlocks);
        ArgumentNullException.ThrowIfNull(feedEvents);

        var validatedChannel = ValidateChannel(channel);
        var validatedUnit = ValidateUnit(unit);

        // Yalnız bu elanın idxal blokları. Manual bloklar və başqa kanalların blokları
        // süzgəcdən keçmir — onlara toxunmaq hüququmuz yoxdur.
        var owned = existingBlocks
            .Where(block =>
                block.Unit == validatedUnit
                && block.IsOwnedBySync
                && block.OriginatesFrom(validatedChannel))
            .ToList();

        var byUid = BuildUidIndex(owned);
        var seenUids = new HashSet<string>(StringComparer.Ordinal);

        var toAdd = new List<ImportedEvent>();
        var unchanged = new List<CalendarBlock>();

        foreach (var incoming in feedEvents)
        {
            if (!seenUids.Add(incoming.Uid))
            {
                // Eyni UID feed-də iki dəfə: təkrarı buraxırıq, yoxsa hər çəkilişdə
                // eyni blok yenidən yaradılardı.
                continue;
            }

            if (byUid.TryGetValue(incoming.Uid, out var existing) && existing.Range == incoming.Range)
            {
                unchanged.Add(existing);
            }
            else
            {
                toAdd.Add(incoming);
            }
        }

        // Feed-də görünməyən bloklar silinməlidir — rezervasiya ləğv olunub.
        // Aralığı dəyişənlər də buraya düşür: köhnə sətir gedir, yenisi ToAdd-dadır.
        var toRemove = owned
            .Where(block => !unchanged.Contains(block))
            .ToList();

        return new ReconciliationPlan(validatedUnit, validatedChannel, toAdd, toRemove, unchanged);
    }

    /// <summary>
    /// UID → blok indeksi. Eyni UID bazada bir dəfədən çox olarsa, birincisi götürülür
    /// və qalanları silinəcəklər siyahısına düşür — təkrar sətir onsuz da qüsurdur.
    /// </summary>
    private static Dictionary<string, CalendarBlock> BuildUidIndex(List<CalendarBlock> blocks)
    {
        var index = new Dictionary<string, CalendarBlock>(blocks.Count, StringComparer.Ordinal);

        foreach (var block in blocks)
        {
            if (block.ExternalUid is { } uid)
            {
                index.TryAdd(uid, block);
            }
        }

        return index;
    }

    private static Channel ValidateChannel(Channel channel)
    {
        if (!Enum.IsDefined(channel))
        {
            throw new DomainException($"Naməlum kanal: {(int)channel}");
        }

        if (channel == Channel.Direct)
        {
            throw new DomainException(
                $"{nameof(Channel.Direct)} feed-i yoxdur — idxal ediləcək heç nə yoxdur.");
        }

        return channel;
    }

    private static UnitId ValidateUnit(UnitId unit) =>
        Enum.IsDefined(unit) ? unit : throw new DomainException($"Naməlum bölmə: {(int)unit}");
}
