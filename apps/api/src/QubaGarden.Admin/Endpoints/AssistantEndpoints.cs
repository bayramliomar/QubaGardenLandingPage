using System.Security.Claims;
using FluentValidation;
using QubaGarden.Admin.Security;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Chat;

namespace QubaGarden.Admin.Endpoints;

internal sealed record UpdateNotesRequest(int Version, string Text);

/// <summary>Saytdakı köməkçi: qaydaları və son söhbətlər.</summary>
internal static class AssistantEndpoints
{
    private const int MaxConversations = 50;

    public static void MapAssistant(this RouteGroupBuilder api)
    {
        api.MapGet("/assistant", GetAsync);
        api.MapPut("/assistant/notes", UpdateAsync)
            .Validate(new UpdateNotesValidator())
            .RequireRateLimiting(RateLimits.Content);
    }

    private static async Task<IResult> GetAsync(IChatReader chats, IAssistantNotesStore store, CancellationToken cancellationToken)
    {
        var notes = await store.GetNotesAsync(cancellationToken).ConfigureAwait(false);

        return Results.Ok(new
        {
            Notes = new { notes.Version, notes.Text },
            Cost = await chats.GetCostAsync(cancellationToken).ConfigureAwait(false),
            // Qonağın internet ünvanı verilmir.
            Conversations = (await chats.GetLatestAsync(MaxConversations, cancellationToken).ConfigureAwait(false))
                .Select(chat => new
                {
                    chat.Id,
                    chat.StartedAt,
                    Messages = chat.Messages.Select(message => new { message.IsGuest, message.Text }),
                }),
        });
    }

    private static async Task<IResult> UpdateAsync(
        UpdateNotesRequest request, UpdateNotes update, ClaimsPrincipal user, CancellationToken cancellationToken) =>
        await update.ExecuteAsync(request.Version, request.Text, user.Identity!.Name!, cancellationToken).ConfigureAwait(false)
            ? Results.NoContent()
            : Results.Problem(
                "Bu mətn başqa pəncərədə dəyişdirilib. Səhifəni yeniləyin.", statusCode: StatusCodes.Status409Conflict);

    private sealed class UpdateNotesValidator : AbstractValidator<UpdateNotesRequest>
    {
        public UpdateNotesValidator() => RuleFor(r => r.Text).NotNull().WithMessage("Mətn göndərilməyib.");
    }
}
