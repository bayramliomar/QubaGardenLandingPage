using System.Security.Claims;
using FluentValidation;
using QubaGarden.Admin.Security;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Content;
using QubaGarden.Domain.Content;

namespace QubaGarden.Admin.Endpoints;

internal sealed record UpdateTextsRequest(int Version, Dictionary<string, string> Values);

/// <summary>Ünvandakı hissənin adı — <c>whyUs</c>.</summary>
internal readonly record struct TextGroupName(TextGroup Group)
{
    public static bool TryParse(string? value, out TextGroupName result)
    {
        var known = Enum.TryParse<TextGroup>(value, ignoreCase: true, out var group) && Enum.IsDefined(group);
        result = new TextGroupName(group);
        return known;
    }
}

internal static class TextEndpoints
{
    private const int HistoryLength = 10;

    public static void MapTexts(this RouteGroupBuilder api)
    {
        api.MapGet("/texts", GetAsync);
        api.MapGet("/texts/{group}/previous", GetPreviousAsync);
        api.MapPut("/texts/{group}", UpdateAsync)
            .Validate(new UpdateTextsValidator())
            .RequireRateLimiting(RateLimits.Content);
    }

    private static async Task<IResult> GetAsync(ISiteTextStore store, CancellationToken cancellationToken) =>
        Results.Ok((await store.GetAllAsync(cancellationToken).ConfigureAwait(false))
            .Select(texts => new { texts.Group, texts.Version, texts.Values }));

    private static async Task<IResult> GetPreviousAsync(
        TextGroupName group, ISiteTextStore store, CancellationToken cancellationToken) =>
        Results.Ok((await store.GetPreviousAsync(group.Group, HistoryLength, cancellationToken).ConfigureAwait(false))
            .Select(revision => new { revision.ReplacedAt, revision.Values }));

    private static async Task<IResult> UpdateAsync(
        TextGroupName group, UpdateTextsRequest request, UpdateTexts update, ClaimsPrincipal user, CancellationToken cancellationToken) =>
        await update.ExecuteAsync(group.Group, request.Version, request.Values, user.Identity!.Name!, cancellationToken).ConfigureAwait(false)
            ? Results.NoContent()
            : Results.Problem(
                "Bu mətnlər başqa pəncərədə dəyişdirilib. Səhifəni yeniləyin.", statusCode: StatusCodes.Status409Conflict);

    private sealed class UpdateTextsValidator : AbstractValidator<UpdateTextsRequest>
    {
        public UpdateTextsValidator() => RuleFor(r => r.Values)
            .Must(values => values is not null && values.Values.All(text => text is not null))
            .WithMessage("Mətnlərin siyahısı düzgün deyil.");
    }
}
