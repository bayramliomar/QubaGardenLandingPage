namespace QubaGarden.Domain.Common;

/// <summary>
/// Yarıaçıq tarix aralığı: <c>[Start, End)</c> — <see cref="Start"/> daxildir, <see cref="End"/> daxil deyil.
/// </summary>
/// <remarks>
/// Yarıaçıq olması qəsdlidir və iCal (RFC 5545) ilə eynidir: qonaq 10-da gəlib 12-də çıxırsa,
/// aralıq <c>[10, 12)</c>-dir və 12-si başqa qonağa satıla bilər. Qapalı aralıqla bu gün itərdi.
/// </remarks>
public readonly record struct DateRange : IComparable<DateRange>
{
    public DateOnly Start { get; }
    public DateOnly End { get; }

    public DateRange(DateOnly start, DateOnly end)
    {
        if (end <= start)
        {
            throw new DomainException(
                $"Aralığın sonu başlanğıcından sonra olmalıdır. Verilən: [{start:O}, {end:O})");
        }

        Start = start;
        End = end;
    }

    /// <summary>Aralıqdakı gecə sayı.</summary>
    public int Nights => End.DayNumber - Start.DayNumber;

    /// <summary>Verilən gün bu aralığa düşürmü.</summary>
    public bool Contains(DateOnly day) => day >= Start && day < End;

    /// <summary>
    /// İki aralıq ortaq ən azı bir gün paylaşırmı.
    /// Toxunan aralıqlar — <c>[1,5)</c> və <c>[5,9)</c> — üst-üstə düşmür.
    /// </summary>
    public bool Overlaps(DateRange other) => Start < other.End && other.Start < End;

    /// <summary>Aralarında boşluq olmadan bitişikdirmi (<c>[1,5)</c> və <c>[5,9)</c>).</summary>
    public bool IsAdjacentTo(DateRange other) => End == other.Start || other.End == Start;

    /// <summary>Üst-üstə düşən və ya bitişik aralıqları birləşdirir.</summary>
    public DateRange Merge(DateRange other)
    {
        if (!Overlaps(other) && !IsAdjacentTo(other))
        {
            throw new DomainException(
                $"Ayrı aralıqları birləşdirmək olmaz: {this} və {other}");
        }

        return new DateRange(
            Start <= other.Start ? Start : other.Start,
            End >= other.End ? End : other.End);
    }

    public int CompareTo(DateRange other)
    {
        var byStart = Start.CompareTo(other.Start);
        return byStart != 0 ? byStart : End.CompareTo(other.End);
    }

    public static bool operator <(DateRange left, DateRange right) => left.CompareTo(right) < 0;
    public static bool operator >(DateRange left, DateRange right) => left.CompareTo(right) > 0;
    public static bool operator <=(DateRange left, DateRange right) => left.CompareTo(right) <= 0;
    public static bool operator >=(DateRange left, DateRange right) => left.CompareTo(right) >= 0;

    public override string ToString() => $"[{Start:yyyy-MM-dd}, {End:yyyy-MM-dd})";
}
