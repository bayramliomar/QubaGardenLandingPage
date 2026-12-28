using System.Globalization;
using System.Text.RegularExpressions;

namespace QubaGarden.Domain.Visits;

/// <summary>Ziyarətin bir addımı: qonaq bölməyə gəlib və ya nəyəsə basıb.</summary>
/// <param name="At">Saytda keçirdiyi neçənci saniyədə.</param>
/// <param name="Name">Bölmə (<see cref="Sections"/>) və ya əməliyyat (<see cref="VisitActions"/>).</param>
/// <param name="Floor">Hansı mərtəbəyə aiddir: <c>floor1</c>, <c>floor2</c>, <c>whole</c>; aid deyilsə <c>null</c>.</param>
public sealed partial record VisitStep(int At, string Name, string? Floor)
{
    /// <summary>Saytın bölmələri (<c>LandingPage.tsx</c>-dəki <c>section id</c>) və ayrıca səhifələri.</summary>
    public static readonly IReadOnlySet<string> Sections = new HashSet<string>(StringComparer.Ordinal)
    {
        "hero", "booking", "floors", "about", "amenities", "whyus", "location", "partnership", "privacy",
    };

    public bool IsSection => Sections.Contains(Name);

    /// <summary>Brauzerin yazdığı mətn: <c>12 floors</c>, <c>40 photos:floor2</c>. Tanınmayan addım <c>null</c>-dur.</summary>
    public static VisitStep? Parse(string? text)
    {
        if (text is null || Pattern().Match(text) is not { Success: true } match)
        {
            return null;
        }

        var name = match.Groups["name"].Value;
        var at = int.Parse(match.Groups["at"].Value, CultureInfo.InvariantCulture);
        return at <= SiteVisit.MaxSeconds && (Sections.Contains(name) || VisitActions.All.Contains(name))
            ? new VisitStep(at, name, match.Groups["floor"] is { Success: true, Value: var floor } ? floor : null)
            : null;
    }

    [GeneratedRegex(@"\A(?<at>[0-9]{1,5}) (?<name>[a-zA-Z]{1,20})(:(?<floor>floor1|floor2|whole))?\z", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();
}
