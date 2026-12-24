using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Content;

namespace QubaGarden.Application.Abstractions;

/// <summary>Bir bölmə, mediası göstərilmə sırası ilə.</summary>
public sealed record SectionContent(SectionKey Key, int Version, IReadOnlyList<MediaAsset> Media);

/// <summary>Bölmənin əvvəlki halı.</summary>
public sealed record PreviousContent(DateTimeOffset ReplacedAt, IReadOnlyList<MediaAsset> Media);

/// <summary>Saytda görünən məzmunu oxuyur — açıq API yalnız bunu alır.</summary>
public interface ISiteContentReader
{
    /// <summary>Hələ gözləmədə olan dəyişikliklər daxil deyil.</summary>
    Task<IReadOnlyList<SectionContent>> GetPublishedAsync(DateTimeOffset now, CancellationToken cancellationToken);
}

/// <summary>Saytın məzmununu dəyişir.</summary>
public interface ISiteContentStore : ISiteContentReader
{
    /// <summary>Paneldəki hal — son dəyişikliklərlə.</summary>
    Task<IReadOnlyList<SectionContent>> GetSectionsAsync(CancellationToken cancellationToken);

    Task<SiteSection> GetSectionAsync(SectionKey key, CancellationToken cancellationToken);

    Task<IReadOnlyList<MediaAsset>> FindMediaAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    Task<IReadOnlyList<PreviousContent>> GetPreviousAsync(SectionKey key, int count, CancellationToken cancellationToken);

    Task AddMediaAsync(MediaAsset asset, AuditEntry audit, CancellationToken cancellationToken);

    /// <summary><c>false</c> — bölməni bu arada başqası dəyişib.</summary>
    Task<bool> SaveSectionAsync(SectionRevision previous, AuditEntry audit, CancellationToken cancellationToken);
}

/// <summary>Yüklənən faylların yeri.</summary>
public interface IMediaStorage
{
    /// <summary>Faylı yazır və ölçüsünü qaytarır. <paramref name="maxBytes"/> aşılsa yarımçıq faylı silib istisna atır.</summary>
    Task<long> SaveAsync(string name, Stream content, long maxBytes, CancellationToken cancellationToken);
}
