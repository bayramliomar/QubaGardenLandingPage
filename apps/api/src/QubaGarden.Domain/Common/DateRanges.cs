namespace QubaGarden.Domain.Common;

/// <summary>
/// <see cref="DateRange"/> kolleksiyaları üzərində saf əməliyyatlar.
/// </summary>
public static class DateRanges
{
    /// <summary>
    /// Aralıqları sıralayır, üst-üstə düşən və bitişik olanları birləşdirir.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Nəticə <b>normal formadadır</b>: sıralanmış, ayrıq (disjoint) və bitişik olmayan.
    /// İki fərqli blok dəsti eyni günləri örtürsə, normal formaları da eynidir —
    /// bu, müqayisəni və iCal ixracını sadələşdirir.
    /// </para>
    /// <para>
    /// Bitişik aralıqlar da birləşdirilir: <c>[10,12)</c> və <c>[12,14)</c> → <c>[10,14)</c>.
    /// Aralarında boş gün yoxdur, ona görə iki ayrı VEVENT yazmağın mənası olmazdı.
    /// </para>
    /// </remarks>
    public static IReadOnlyList<DateRange> Normalize(IEnumerable<DateRange> ranges)
    {
        ArgumentNullException.ThrowIfNull(ranges);

        var sorted = ranges.ToList();
        if (sorted.Count <= 1)
        {
            return sorted;
        }

        sorted.Sort();

        var merged = new List<DateRange>(sorted.Count) { sorted[0] };

        for (var i = 1; i < sorted.Count; i++)
        {
            var current = sorted[i];
            var last = merged[^1];

            if (last.Overlaps(current) || last.IsAdjacentTo(current))
            {
                merged[^1] = last.Merge(current);
            }
            else
            {
                merged.Add(current);
            }
        }

        return merged;
    }

    /// <summary>Verilən gün aralıqlardan hər hansı birinə düşürmü.</summary>
    public static bool Covers(IEnumerable<DateRange> ranges, DateOnly day)
    {
        ArgumentNullException.ThrowIfNull(ranges);

        return ranges.Any(range => range.Contains(day));
    }

    /// <summary>
    /// Verilən aralığın <b>hər hansı</b> günü örtülübmü.
    /// Tam örtülmə tələb olunmur — bir gecə belə kifayətdir ki, aralıq satıla bilməsin.
    /// </summary>
    public static bool OverlapsAny(IEnumerable<DateRange> ranges, DateRange range)
    {
        ArgumentNullException.ThrowIfNull(ranges);

        return ranges.Any(existing => existing.Overlaps(range));
    }

    /// <summary><paramref name="range"/>-in <paramref name="holes"/> ilə örtülməyən hissələri.</summary>
    public static IReadOnlyList<DateRange> Subtract(DateRange range, IEnumerable<DateRange> holes)
    {
        ArgumentNullException.ThrowIfNull(holes);

        var rest = new List<DateRange>();
        var cursor = range.Start;

        foreach (var hole in Normalize(holes).Where(range.Overlaps))
        {
            if (hole.Start > cursor)
            {
                rest.Add(new DateRange(cursor, hole.Start));
            }

            cursor = hole.End;
        }

        if (cursor < range.End)
        {
            rest.Add(new DateRange(cursor, range.End));
        }

        return rest;
    }
}
