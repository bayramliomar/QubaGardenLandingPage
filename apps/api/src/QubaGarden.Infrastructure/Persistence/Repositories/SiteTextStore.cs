using Microsoft.EntityFrameworkCore;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Content;

namespace QubaGarden.Infrastructure.Persistence.Repositories;

internal sealed class SiteTextStore(QubaGardenDbContext context) : ISiteTextReader, ISiteTextStore
{
    /// <summary>Bir dəqiqədə bundan çox dəyişiklik gözlənilmir.</summary>
    private const int MaxRecentRevisions = 50;

    public async Task<IReadOnlyDictionary<string, string>> GetPublishedAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var published = new Dictionary<string, string>();

        foreach (var texts in await GetAllAsync(cancellationToken).ConfigureAwait(false))
        {
            // Çox vaxt gözləyən dəyişiklik olmur və tarixçəyə baxmaq lazım deyil.
            var revisions = now - texts.UpdatedAt >= ChangeHold.Delay
                ? []
                : await GetPreviousAsync(texts.Group, MaxRecentRevisions, cancellationToken).ConfigureAwait(false);

            foreach (var (key, text) in texts.PublishedValues(revisions, now))
            {
                published[key] = text;
            }
        }

        return published;
    }

    public async Task<IReadOnlyList<SiteTexts>> GetAllAsync(CancellationToken cancellationToken) =>
        await context.SiteTexts.AsNoTracking()
            .OrderBy(t => t.Group)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    public Task<SiteTexts> GetAsync(TextGroup group, CancellationToken cancellationToken) =>
        context.SiteTexts.SingleAsync(t => t.Group == group, cancellationToken);

    public async Task<IReadOnlyList<TextRevision>> GetPreviousAsync(
        TextGroup group, int count, CancellationToken cancellationToken) =>
        await context.TextRevisions.AsNoTracking()
            .Where(r => r.Group == group)
            .OrderByDescending(r => r.ReplacedAt)
            .Take(count)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    public async Task<bool> SaveAsync(TextRevision previous, AuditEntry audit, CancellationToken cancellationToken)
    {
        context.TextRevisions.Add(previous);
        context.AuditLog.Add(audit);

        try
        {
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}
