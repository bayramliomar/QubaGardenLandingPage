using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using QubaGarden.Admin.Security;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Content;
using QubaGarden.Domain.Content;
using QubaGarden.Infrastructure.Content;

namespace QubaGarden.Admin.Endpoints;

internal sealed record UpdateSectionRequest(int Version, IReadOnlyList<Guid> MediaIds);

/// <param name="Preview">Paneldə göstərilən kiçik video; hazır deyilsə <c>null</c>.</param>
/// <param name="Sizes">Videonun hazır ölçüləri.</param>
/// <param name="Failed">Video çevrilmədi.</param>
internal sealed record MediaResponse(Guid Id, MediaKind Kind, string Url, string? Preview, IReadOnlyList<int> Sizes, bool Failed);

/// <summary>Ünvandakı bölmə adı — <c>floor1Gallery</c>.</summary>
internal readonly record struct SectionName(SectionKey Key)
{
    public static bool TryParse(string? value, out SectionName result)
    {
        var known = Enum.TryParse<SectionKey>(value, ignoreCase: true, out var key) && Enum.IsDefined(key);
        result = new SectionName(key);
        return known;
    }
}

internal static class ContentEndpoints
{
    private const int HistoryLength = 10;

    public static void MapContent(this RouteGroupBuilder api)
    {
        api.MapGet("/content", GetAsync);
        api.MapGet("/content/{section}/previous", GetPreviousAsync);
        api.MapPut("/content/{section}", UpdateAsync)
            .Validate(new UpdateSectionValidator())
            .RequireRateLimiting(RateLimits.Content);
        api.MapPost("/media", UploadAsync)
            .WithMetadata(new RequestSizeLimitAttribute(UploadMedia.MaxVideoBytes + 1024))
            .RequireRateLimiting(RateLimits.Content);
    }

    private static async Task<IResult> GetAsync(
        ISiteContentStore store, IOptions<MediaOptions> media, CancellationToken cancellationToken)
    {
        var sections = await store.GetSectionsAsync(cancellationToken).ConfigureAwait(false);

        return Results.Ok(sections.Select(section => new
        {
            section.Key,
            section.Version,
            Media = section.Media.Select(asset => ToResponse(asset, media.Value)),
        }));
    }

    private static async Task<IResult> GetPreviousAsync(
        SectionName section, ISiteContentStore store, IOptions<MediaOptions> media, CancellationToken cancellationToken)
    {
        var previous = await store.GetPreviousAsync(section.Key, HistoryLength, cancellationToken).ConfigureAwait(false);

        return Results.Ok(previous.Select(revision => new
        {
            revision.ReplacedAt,
            Media = revision.Media.Select(asset => ToResponse(asset, media.Value)),
        }));
    }

    private static async Task<IResult> UpdateAsync(
        SectionName section, UpdateSectionRequest request, UpdateSection update, ClaimsPrincipal user, CancellationToken cancellationToken) =>
        await update.ExecuteAsync(section.Key, request.Version, request.MediaIds, user.Identity!.Name!, cancellationToken).ConfigureAwait(false)
            ? Results.NoContent()
            : Results.Problem(
                "Bu bölmə başqa pəncərədə dəyişdirilib. Səhifəni yeniləyin.", statusCode: StatusCodes.Status409Conflict);

    private static async Task<IResult> UploadAsync(
        HttpRequest request, UploadMedia upload, IOptions<MediaOptions> media, ClaimsPrincipal user, CancellationToken cancellationToken) =>
        Results.Ok(ToResponse(
            await upload.ExecuteAsync(request.Body, user.Identity!.Name!, cancellationToken).ConfigureAwait(false), media.Value));

    private static MediaResponse ToResponse(MediaAsset asset, MediaOptions media) =>
        ToResponse(asset, media, media.CopiesOf(asset));

    private static MediaResponse ToResponse(MediaAsset asset, MediaOptions media, IReadOnlyList<VideoCopy> copies) => new(
        asset.Id, asset.Kind, media.UrlOf(asset), copies.Count > 0 ? copies[0].Url : null,
        [.. copies.Where(copy => copy.Url.EndsWith(".webm", StringComparison.Ordinal)).Select(copy => copy.Size)],
        asset.Kind == MediaKind.Video && media.IsConversionFailed(asset));

    private sealed class UpdateSectionValidator : AbstractValidator<UpdateSectionRequest>
    {
        public UpdateSectionValidator() => RuleFor(r => r.MediaIds)
            .Must(ids => ids is { Count: <= 100 })
            .WithMessage("Fayl siyahısı düzgün deyil.");
    }
}
