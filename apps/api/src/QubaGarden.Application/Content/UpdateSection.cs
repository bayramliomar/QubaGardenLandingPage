using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Content;

namespace QubaGarden.Application.Content;

/// <summary>Bölmənin şəkil və videolarını, sırası ilə birlikdə əvəz edir.</summary>
public sealed class UpdateSection(ISiteContentStore store, TimeProvider timeProvider)
{
    /// <summary><c>false</c> — bölmə başqa pəncərədə dəyişdirilib.</summary>
    public async Task<bool> ExecuteAsync(
        SectionKey key, int expectedVersion, IReadOnlyList<Guid> mediaIds, string actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mediaIds);

        var section = await store.GetSectionAsync(key, cancellationToken).ConfigureAwait(false);

        if (section.Version != expectedVersion)
        {
            return false;
        }

        var found = (await store.FindMediaAsync(mediaIds, cancellationToken).ConfigureAwait(false)).ToDictionary(m => m.Id);

        if (mediaIds.Any(id => !found.ContainsKey(id)))
        {
            throw new DomainException("Fayl tapılmadı. Yenidən yükləyin.");
        }

        var now = timeProvider.GetUtcNow();
        var previous = section.Replace([.. mediaIds.Select(id => found[id])], actor, now);
        var audit = AuditEntry.Record("content.updated", actor, $"{key}: {previous.MediaIds.Count} → {mediaIds.Count}", now);

        return await store.SaveSectionAsync(previous, audit, cancellationToken).ConfigureAwait(false);
    }
}
