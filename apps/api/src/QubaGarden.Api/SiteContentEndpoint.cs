using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Content;
using QubaGarden.Infrastructure.Content;

namespace QubaGarden.Api;

/// <summary><c>GET /v1/site</c> — saytın və qonaq tətbiqinin göstərdiyi şəkil, video və dəyişdirilmiş mətnlər.</summary>
/// <remarks>
/// Açıqdır və yalnız oxuyur. Ünvan versiyalıdır: telefondakı köhnə tətbiq yenilənməyə bilər,
/// ona görə cavabdakı sahələr silinmir və adı dəyişmir.
/// </remarks>
internal static class SiteContentEndpoint
{
    public static void MapSiteContent(this IEndpointRouteBuilder app) => app.MapGet("/v1/site", HandleAsync);

    private static async Task<IResult> HandleAsync(
        ISiteContentReader reader, ISiteTextReader textReader, TimeProvider timeProvider, IOptions<MediaOptions> media,
        HttpResponse response, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var sections = await reader.GetPublishedAsync(now, cancellationToken).ConfigureAwait(false);
        var texts = await textReader.GetPublishedAsync(now, cancellationToken).ConfigureAwait(false);

        // Gözləmə bitəndə dəyişiklik səhifə yenilənən kimi görünməlidir.
        response.Headers.CacheControl = "no-cache";
        var content = sections.ToDictionary(
            section => Name(section.Key),
            object (section) => section.Media.Select(asset => Describe(asset, media.Value)));
        content["texts"] = texts;
        return Results.Ok(content);
    }

    private static SiteMedia Describe(MediaAsset asset, MediaOptions media)
    {
        var copies = media.CopiesOf(asset);
        return new SiteMedia(
            asset.Kind == MediaKind.Video ? "video" : "image", media.UrlOf(asset), copies.Count > 0 ? copies : null);
    }

    /// <param name="Kind"><c>image</c> və ya <c>video</c>.</param>
    /// <param name="Url">Orijinal fayl.</param>
    /// <param name="Sources">Videonun kiçik nüsxələri; yoxdursa, sahə cavabda olmur.</param>
    private sealed record SiteMedia(
        string Kind, string Url,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<VideoCopy>? Sources);

    private static string Name(SectionKey key) => key switch
    {
        SectionKey.Hero => "hero",
        SectionKey.About => "about",
        SectionKey.Floor1Gallery => "floor1Gallery",
        SectionKey.Floor2Gallery => "floor2Gallery",
        SectionKey.Floor1Video => "floor1Video",
        SectionKey.Floor2Video => "floor2Video",
        >= SectionKey.Floor1Room1 and <= SectionKey.Floor1Room5 => $"floor1Room{key - SectionKey.Floor1Room1 + 1}",
        >= SectionKey.Floor2Room1 and <= SectionKey.Floor2Room6 => $"floor2Room{key - SectionKey.Floor2Room1 + 1}",
        _ => throw new ArgumentOutOfRangeException(nameof(key)),
    };
}
