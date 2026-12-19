using QubaGarden.Domain.Common;

namespace QubaGarden.Domain.Units;

/// <summary>
/// Bölmələrin tərkib münasibəti: <c>WholeHouse ⊃ { Floor1, Floor2 }</c>.
/// </summary>
/// <remarks>
/// <para>Saf məntiqdir — I/O yoxdur, tam test olunur.</para>
/// <para>
/// <b>Qardaşlar bir-birinə təsir etmir.</b> Floor2 tutulması Floor1-i bağlamır —
/// onlar fiziki olaraq ayrı mərtəbələrdir.
/// </para>
/// </remarks>
public static class UnitHierarchy
{
    private static readonly UnitId[] Empty = [];

    private static readonly Dictionary<UnitId, UnitId[]> ChildrenMap = new()
    {
        [UnitId.Floor1] = Empty,
        [UnitId.Floor2] = Empty,
        [UnitId.WholeHouse] = [UnitId.Floor1, UnitId.Floor2],
    };

    private static readonly Dictionary<UnitId, UnitId[]> ParentsMap = new()
    {
        [UnitId.Floor1] = [UnitId.WholeHouse],
        [UnitId.Floor2] = [UnitId.WholeHouse],
        [UnitId.WholeHouse] = Empty,
    };

    /// <summary>Bütün bölmələr.</summary>
    public static IReadOnlyList<UnitId> All { get; } =
        [UnitId.Floor1, UnitId.Floor2, UnitId.WholeHouse];

    /// <summary>Birbaşa övladlar.</summary>
    public static IReadOnlyList<UnitId> Children(UnitId unit) => Lookup(ChildrenMap, unit);

    /// <summary>Birbaşa valideynlər.</summary>
    public static IReadOnlyList<UnitId> Parents(UnitId unit) => Lookup(ParentsMap, unit);

    /// <summary>Bütün övladlar — dolayı olanlar da daxil.</summary>
    public static IReadOnlyList<UnitId> Descendants(UnitId unit) => Walk(unit, ChildrenMap);

    /// <summary>Bütün valideynlər — dolayı olanlar da daxil.</summary>
    public static IReadOnlyList<UnitId> Ancestors(UnitId unit) => Walk(unit, ParentsMap);

    /// <summary>
    /// Bu bölmənin doluluğuna təsir edən bütün bölmələr — <b>özü daxil</b>.
    /// Yəni valideynlər ∪ övladlar ∪ özü. Qardaşlar daxil <b>deyil</b>.
    /// </summary>
    public static IReadOnlyList<UnitId> OccupancySources(UnitId unit)
    {
        var result = new List<UnitId> { Validate(unit) };
        result.AddRange(Ancestors(unit));
        result.AddRange(Descendants(unit));
        return result;
    }

    private static UnitId[] Lookup(Dictionary<UnitId, UnitId[]> map, UnitId unit) =>
        map[Validate(unit)];

    private static List<UnitId> Walk(UnitId unit, Dictionary<UnitId, UnitId[]> map)
    {
        var seen = new HashSet<UnitId>();
        var result = new List<UnitId>();
        var queue = new Queue<UnitId>(map[Validate(unit)]);

        while (queue.Count > 0)
        {
            var next = queue.Dequeue();
            if (!seen.Add(next))
            {
                continue;
            }

            result.Add(next);
            foreach (var further in map[next])
            {
                queue.Enqueue(further);
            }
        }

        return result;
    }

    private static UnitId Validate(UnitId unit) =>
        Enum.IsDefined(unit) ? unit : throw new DomainException($"Naməlum bölmə: {(int)unit}");
}
