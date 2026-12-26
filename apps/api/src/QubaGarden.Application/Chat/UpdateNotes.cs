using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Audit;

namespace QubaGarden.Application.Chat;

/// <summary>Köməkçinin qaydalarını əvəz edir.</summary>
public sealed class UpdateNotes(IAssistantNotesStore store, TimeProvider timeProvider)
{
    /// <summary><c>false</c> — mətn başqa pəncərədə dəyişdirilib.</summary>
    public async Task<bool> ExecuteAsync(int expectedVersion, string text, string actor, CancellationToken cancellationToken = default)
    {
        var notes = await store.GetNotesAsync(cancellationToken).ConfigureAwait(false);

        if (notes.Version != expectedVersion)
        {
            return false;
        }

        var now = timeProvider.GetUtcNow();
        notes.Replace(text, now);

        return await store
            .SaveAsync(AuditEntry.Record("assistant.updated", actor, $"{notes.Text.Length} hərf", now), cancellationToken)
            .ConfigureAwait(false);
    }
}
