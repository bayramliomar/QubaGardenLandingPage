using QubaGarden.Domain.Common;

namespace QubaGarden.Domain.Content;

/// <summary>Saytın dəyişdirilə bilən yerləri. Dəyərlər DB-də saxlanılır.</summary>
public enum SectionKey
{
    Hero = 1,
    About = 2,
    Floor1Gallery = 3,
    Floor2Gallery = 4,
    Floor1Video = 5,
    Floor2Video = 6,
}

/// <summary>Bir bölmənin məzmunu: sıralanmış media siyahısı.</summary>
public sealed class SiteSection
{
    private SiteSection()
    {
    }

    public SectionKey Key { get; private set; }

    public List<Guid> MediaIds { get; private set; } = [];

    /// <summary>Hər dəyişiklikdə artır: köhnə səhifə yenisinin üstünə yaza bilmir.</summary>
    public int Version { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static SiteSection Create(SectionKey key, IEnumerable<Guid> mediaIds, DateTimeOffset createdAt) =>
        new() { Key = key, MediaIds = [.. mediaIds], Version = 1, UpdatedAt = createdAt };

    /// <summary>Məzmunu dəyişir və <b>əvvəlki</b> halı tarixçə üçün qaytarır.</summary>
    public SectionRevision Replace(IReadOnlyList<MediaAsset> media, string changedBy, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(media);

        var (min, max, imagesAllowed, videosAllowed) = Rules(Key);

        if (media.Count < min)
        {
            throw new DomainException("Bu bölmə boş qala bilməz.");
        }

        if (media.Count > max)
        {
            throw new DomainException($"Bu bölmədə ən çox {max} fayl ola bilər.");
        }

        if (media.Any(m => m.Kind == MediaKind.Image ? !imagesAllowed : !videosAllowed))
        {
            throw new DomainException(imagesAllowed ? "Bu bölməyə yalnız şəkil qoyulur." : "Bu bölməyə yalnız video qoyulur.");
        }

        if (media.DistinctBy(m => m.Id).Count() != media.Count)
        {
            throw new DomainException("Eyni fayl iki dəfə əlavə edilib.");
        }

        var previous = SectionRevision.Create(Key, MediaIds, changedBy, now);
        MediaIds = [.. media.Select(m => m.Id)];
        Version++;
        UpdatedAt = now;
        return previous;
    }

    /// <summary>
    /// Saytda görünən hal: <see cref="ChangeHold.Delay"/> qədər dəyişmədən qalmış sonuncu məzmun.
    /// Bu müddətdə geri alınan dəyişiklik saytda heç vaxt görünmür.
    /// </summary>
    /// <param name="revisions">Bu bölmənin əvvəlki halları.</param>
    public IReadOnlyList<Guid> PublishedMediaIds(IEnumerable<SectionRevision> revisions, DateTimeOffset now)
    {
        if (now - UpdatedAt >= ChangeHold.Delay)
        {
            return MediaIds;
        }

        var newestFirst = revisions.OrderByDescending(revision => revision.ReplacedAt).ToList();

        for (var i = 0; i < newestFirst.Count; i++)
        {
            var isOldest = i == newestFirst.Count - 1;
            if (isOldest || newestFirst[i].ReplacedAt - newestFirst[i + 1].ReplacedAt >= ChangeHold.Delay)
            {
                return newestFirst[i].MediaIds;
            }
        }

        return MediaIds;
    }

    private static (int Min, int Max, bool Images, bool Videos) Rules(SectionKey key) => key switch
    {
        SectionKey.Hero => (1, 10, true, true),
        SectionKey.About => (1, 1, false, true),
        SectionKey.Floor1Gallery or SectionKey.Floor2Gallery => (1, 40, true, false),
        SectionKey.Floor1Video or SectionKey.Floor2Video => (0, 1, false, true),
        _ => throw new DomainException($"Naməlum bölmə: {(int)key}"),
    };
}

/// <summary>Bölmənin dəyişiklikdən əvvəlki halı. Append-only.</summary>
public sealed class SectionRevision
{
    private SectionRevision() => ReplacedBy = string.Empty;

    public Guid Id { get; private set; }

    public SectionKey Section { get; private set; }

    public List<Guid> MediaIds { get; private set; } = [];

    public string ReplacedBy { get; private set; }

    public DateTimeOffset ReplacedAt { get; private set; }

    internal static SectionRevision Create(
        SectionKey section, IEnumerable<Guid> mediaIds, string replacedBy, DateTimeOffset replacedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(replacedBy);

        return new SectionRevision
        {
            Id = Guid.CreateVersion7(replacedAt),
            Section = section,
            MediaIds = [.. mediaIds],
            ReplacedBy = replacedBy,
            ReplacedAt = replacedAt,
        };
    }
}
