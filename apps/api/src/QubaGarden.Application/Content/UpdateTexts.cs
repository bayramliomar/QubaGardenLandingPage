using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Content;

namespace QubaGarden.Application.Content;

/// <summary>Saytın bir hissəsinin mətnlərini əvəz edir.</summary>
public sealed class UpdateTexts(ISiteTextStore store, TimeProvider timeProvider)
{
    /// <summary><c>false</c> — mətnlər başqa pəncərədə dəyişdirilib.</summary>
    public async Task<bool> ExecuteAsync(
        TextGroup group, int expectedVersion, IReadOnlyDictionary<string, string> values, string actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(values);

        var texts = await store.GetAsync(group, cancellationToken).ConfigureAwait(false);

        if (texts.Version != expectedVersion)
        {
            return false;
        }

        var now = timeProvider.GetUtcNow();
        var previous = texts.Replace(values, actor, now);
        var changed = previous.Values.Keys.Union(values.Keys)
            .Count(key => previous.Values.GetValueOrDefault(key) != values.GetValueOrDefault(key));
        var audit = AuditEntry.Record("texts.updated", actor, $"{group}: {changed} mətn", now);

        return await store.SaveAsync(previous, audit, cancellationToken).ConfigureAwait(false);
    }
}
