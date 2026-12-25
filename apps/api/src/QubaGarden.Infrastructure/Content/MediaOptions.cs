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

    /// <summary>Bütün faylların ümumi həddi: panel serverin diskini doldura bilməz.</summary>
    public long MaxTotalBytes { get; set; } = 20L * 1024 * 1024 * 1024;

    // Adları deploy/server/convert-videos.sh verir.
    private static readonly (int Size, string Format)[] VideoCopies = [(480, "webm"), (720, "webm"), (1080, "webm"), (720, "mp4")];

    /// <summary>Videonun hazır olan kiçik nüsxələri. Çevrilmə bitməyibsə, boşdur.</summary>
    public IReadOnlyList<VideoCopy> CopiesOf(MediaAsset asset)
    {
        ArgumentNullException.ThrowIfNull(asset);

        return asset.Kind != MediaKind.Video
            ? []
            : [.. VideoCopies
                .Select(copy => (copy.Size, Name: $"{asset.Id:N}-{copy.Size}.{copy.Format}"))
                .Where(copy => File.Exists(Path.Combine(LocalPath, copy.Name)))
                .Select(copy => new VideoCopy(copy.Size, PublicBaseUrl + copy.Name))];
    }

    /// <summary>Çevrilmə alınmayıb: sayt orijinalı göstərir.</summary>
    public bool IsConversionFailed(MediaAsset asset)
    {
        ArgumentNullException.ThrowIfNull(asset);

        return File.Exists(Path.Combine(LocalPath, $"{asset.Id:N}.failed"));
    }

    public string UrlOf(MediaAsset asset)
    {
        ArgumentNullException.ThrowIfNull(asset);

        return asset.Location.StartsWith("https://", StringComparison.Ordinal) ? asset.Location : PublicBaseUrl + asset.Location;
    }
}

/// <summary>Videonun kiçik nüsxəsi.</summary>
/// <param name="Size">Şəklin qısa tərəfi, piksellə.</param>
/// <param name="Url">Brauzerin gördüyü ünvan.</param>
public sealed record VideoCopy(int Size, string Url);
