using System.Text.RegularExpressions;
using QubaGarden.Domain.Common;

namespace QubaGarden.Domain.Content;

/// <summary>Saytın mətnləri dəyişdirilən hissələri. Dəyərlər DB-də saxlanılır.</summary>
public enum TextGroup
{
    Nav = 1,
    Hero = 2,
    Booking = 3,
    About = 4,
    Floors = 5,
    Amenities = 6,
    WhyUs = 7,
    Location = 8,
    Footer = 9,
    /// <summary>Telefon nömrələri — bütün dillərdə eynidir.</summary>
    Contact = 10,
}

/// <summary>
/// Bir hissənin paneldən dəyişdirilmiş mətnləri: <c>az.hero.title</c> → mətn,
/// <c>all.contact.phone</c> → nömrə. İlkin mətnlər saytın
/// öz kodundadır, burada olmayan mətn dəyişdirilməyib. Siyahıda hər sətir bir bənddir.
/// </summary>
public sealed partial class SiteTexts
{
    public const int MaxLength = 1000;

    private const int MaxCount = 400;

    private SiteTexts()
    {
    }

    public TextGroup Group { get; private set; }

    public Dictionary<string, string> Values { get; private set; } = [];

    /// <summary>Hər dəyişiklikdə artır: köhnə səhifə yenisinin üstünə yaza bilmir.</summary>
    public int Version { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static SiteTexts Create(TextGroup group, DateTimeOffset createdAt) =>
        new() { Group = group, Version = 1, UpdatedAt = createdAt };

    /// <summary>Mətnləri əvəz edir və <b>əvvəlki</b> halı tarixçə üçün qaytarır.</summary>
    public TextRevision Replace(IReadOnlyDictionary<string, string> values, string changedBy, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (values.Count > MaxCount || values.Keys.Any(key => !IsKeyOf(Group, key)))
        {
            throw new DomainException("Mətnlərin siyahısı düzgün deyil.");
        }

        if (values.Values.Any(string.IsNullOrWhiteSpace))
        {
            throw new DomainException("Mətn boş ola bilməz.");
        }

        if (values.Values.Any(text => text.Length > MaxLength))
        {
            throw new DomainException($"Bir mətn ən çox {MaxLength} hərf ola bilər.");
        }

        if (values.Values.Any(text => text.Any(c => char.IsControl(c) && c != '\n')))
        {
            throw new DomainException("Mətndə görünməyən işarə var. Mətni əllə yazın.");
        }

        if (Group == TextGroup.Contact && values.Values.Any(number => !PhonePattern().IsMatch(number)))
        {
            throw new DomainException("Nömrə düzgün deyil. Ölkə kodu ilə yazın, məsələn: +994501234567");
        }

        var previous = TextRevision.Create(Group, Values, changedBy, now);
        Values = new Dictionary<string, string>(values);
        Version++;
        UpdatedAt = now;
        return previous;
    }

    /// <summary>Saytda görünən hal — bax <see cref="ChangeHold"/>.</summary>
    /// <param name="revisions">Bu hissənin əvvəlki halları.</param>
    public IReadOnlyDictionary<string, string> PublishedValues(IEnumerable<TextRevision> revisions, DateTimeOffset now) =>
        ChangeHold.Published(Values, UpdatedAt, revisions.Select(r => (r.ReplacedAt, r.Values)), now);

    private static bool IsKeyOf(TextGroup group, string key) =>
        KeyPattern().Match(key) is { Success: true } match
        && (match.Groups["language"].Value == "all") == (group == TextGroup.Contact)
        && string.Equals(match.Groups["group"].Value, group.ToString(), StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"\A(?<language>all|az|en|ru|it|ar)\.(?<group>[a-zA-Z]{1,20})(\.[a-zA-Z0-9]{1,30}){1,4}\z", RegexOptions.CultureInvariant)]
    private static partial Regex KeyPattern();

    [GeneratedRegex(@"\A\+[1-9][0-9]{7,14}\z", RegexOptions.CultureInvariant)]
    private static partial Regex PhonePattern();
}

/// <summary>Mətnlərin dəyişiklikdən əvvəlki halı. Append-only.</summary>
public sealed class TextRevision
{
    private TextRevision() => ReplacedBy = string.Empty;

    public Guid Id { get; private set; }

    public TextGroup Group { get; private set; }

    public Dictionary<string, string> Values { get; private set; } = [];

    public string ReplacedBy { get; private set; }

    public DateTimeOffset ReplacedAt { get; private set; }

    internal static TextRevision Create(
        TextGroup group, Dictionary<string, string> values, string replacedBy, DateTimeOffset replacedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(replacedBy);

        return new TextRevision
        {
            Id = Guid.CreateVersion7(replacedAt),
            Group = group,
            Values = values,
            ReplacedBy = replacedBy,
            ReplacedAt = replacedAt,
        };
    }
}
