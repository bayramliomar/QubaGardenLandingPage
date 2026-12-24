using QubaGarden.Domain.Common;

namespace QubaGarden.Domain.Content;

/// <summary>Dəyərlər DB-də saxlanılır.</summary>
public enum MediaKind
{
    Image = 1,
    Video = 2,
}

/// <summary>
/// Saytda göstərilə bilən şəkil və ya video. Karuseldən çıxarılanda silinmir —
/// əvvəlki versiyaya qayıtmaq mümkün qalır.
/// </summary>
public sealed class MediaAsset
{
    /// <summary>EF Core üçün.</summary>
    private MediaAsset() => Location = string.Empty;

    public Guid Id { get; private set; }

    public MediaKind Kind { get; private set; }

    /// <summary>Tam <c>https</c> ünvan, yaxud yaddaşdakı fayl adı.</summary>
    public string Location { get; private set; }

    public long SizeBytes { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static MediaAsset Create(Guid id, MediaKind kind, string location, long sizeBytes, DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(location);

        if (!Enum.IsDefined(kind))
        {
            throw new DomainException($"Naməlum media növü: {(int)kind}");
        }

        return new MediaAsset { Id = id, Kind = kind, Location = location, SizeBytes = sizeBytes, CreatedAt = createdAt };
    }
}
