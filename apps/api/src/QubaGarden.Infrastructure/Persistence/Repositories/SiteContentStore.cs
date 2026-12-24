using Microsoft.EntityFrameworkCore;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Content;

namespace QubaGarden.Infrastructure.Persistence.Repositories;

internal sealed class SiteContentStore(QubaGardenDbContext context) : ISiteContentStore
{
    /// <summary>Bir dəqiqədə bundan çox dəyişiklik gözlənilmir.</summary>
    private const int MaxRecentRevisions = 50;

    public async Task<IReadOnlyList<SectionContent>> GetPublishedAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var sections = await context.SiteSections.AsNoTracking()
            .OrderBy(s => s.Key)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var published = new List<(SiteSection Section, IReadOnlyList<Guid> MediaIds)>();

        foreach (var section in sections)
        {
            // Çox vaxt gözləyən dəyişiklik olmur və tarixçəyə baxmaq lazım deyil.
            var revisions = now - section.UpdatedAt >= ChangeHold.Delay
                ? []
                : await context.SectionRevisions.AsNoTracking()
                    .Where(r => r.Section == section.Key)
                    .OrderByDescending(r => r.ReplacedAt)
                    .Take(MaxRecentRevisions)
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);
            published.Add((section, section.PublishedMediaIds(revisions, now)));
        }

        var media = await LoadAsync(published.SelectMany(p => p.MediaIds), cancellationToken).ConfigureAwait(false);

        return [.. published.Select(p => new SectionContent(p.Section.Key, p.Section.Version, Pick(media, p.MediaIds)))];
    }

    public async Task<IReadOnlyList<SectionContent>> GetSectionsAsync(CancellationToken cancellationToken)
    {
        var sections = await context.SiteSections.AsNoTracking()
            .OrderBy(s => s.Key)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var media = await LoadAsync(sections.SelectMany(s => s.MediaIds), cancellationToken).ConfigureAwait(false);

        return [.. sections.Select(s => new SectionContent(s.Key, s.Version, Pick(media, s.MediaIds)))];
    }

    public Task<SiteSection> GetSectionAsync(SectionKey key, CancellationToken cancellationToken) =>
        context.SiteSections.SingleAsync(s => s.Key == key, cancellationToken);

    public async Task<IReadOnlyList<MediaAsset>> FindMediaAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        [.. (await LoadAsync(ids, cancellationToken).ConfigureAwait(false)).Values];

    public async Task<IReadOnlyList<PreviousContent>> GetPreviousAsync(
        SectionKey key, int count, CancellationToken cancellationToken)
    {
        var revisions = await context.SectionRevisions.AsNoTracking()
            .Where(r => r.Section == key)
            .OrderByDescending(r => r.ReplacedAt)
            .Take(count)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var media = await LoadAsync(revisions.SelectMany(r => r.MediaIds), cancellationToken).ConfigureAwait(false);

        return [.. revisions.Select(r => new PreviousContent(r.ReplacedAt, Pick(media, r.MediaIds)))];
    }

    public async Task AddMediaAsync(MediaAsset asset, AuditEntry audit, CancellationToken cancellationToken)
    {
        context.Media.Add(asset);
        context.AuditLog.Add(audit);
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> SaveSectionAsync(
        SectionRevision previous, AuditEntry audit, CancellationToken cancellationToken)
    {
        context.SectionRevisions.Add(previous);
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

    private async Task<Dictionary<Guid, MediaAsset>> LoadAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken)
    {
        var wanted = ids.Distinct().ToArray();
        return await context.Media.AsNoTracking()
            .Where(m => wanted.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, cancellationToken)
            .ConfigureAwait(false);
    }

    private static List<MediaAsset> Pick(Dictionary<Guid, MediaAsset> media, IEnumerable<Guid> ids) =>
        [.. ids.Where(media.ContainsKey).Select(id => media[id])];
}
