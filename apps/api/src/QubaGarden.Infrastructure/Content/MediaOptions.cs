using QubaGarden.Domain.Content;

namespace QubaGarden.Infrastructure.Content;

/// <summary>Yüklənən faylların yeri və ünvanı.</summary>
public sealed class MediaOptions
{
    public const string Section = "Media";

    /// <summary>Faylların qovluğu.</summary>
    public string LocalPath { get; set; } = string.Empty;

    /// <summary>Brauzerin gördüyü ünvan, <c>/</c> ilə bitir.</summary>
    public string PublicBaseUrl { get; set; } = string.Empty;

    public string UrlOf(MediaAsset asset)
    {
        ArgumentNullException.ThrowIfNull(asset);

        return asset.Location.StartsWith("https://", StringComparison.Ordinal) ? asset.Location : PublicBaseUrl + asset.Location;
    }
}
