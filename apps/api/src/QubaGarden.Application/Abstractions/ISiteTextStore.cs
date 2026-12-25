using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Content;

namespace QubaGarden.Application.Abstractions;

/// <summary>Saytda görünən dəyişdirilmiş mətnlər — açıq API yalnız bunu alır.</summary>
public interface ISiteTextReader
{
    /// <summary>Bütün hissələr birlikdə. Hələ gözləmədə olan dəyişikliklər daxil deyil.</summary>
    Task<IReadOnlyDictionary<string, string>> GetPublishedAsync(DateTimeOffset now, CancellationToken cancellationToken);
}

/// <summary>Saytın mətnlərini dəyişir.</summary>
public interface ISiteTextStore
{
    /// <summary>Paneldəki hal — son dəyişikliklərlə.</summary>
    Task<IReadOnlyList<SiteTexts>> GetAllAsync(CancellationToken cancellationToken);

    Task<SiteTexts> GetAsync(TextGroup group, CancellationToken cancellationToken);

    Task<IReadOnlyList<TextRevision>> GetPreviousAsync(TextGroup group, int count, CancellationToken cancellationToken);

    /// <summary><c>false</c> — mətnləri bu arada başqası dəyişib.</summary>
    Task<bool> SaveAsync(TextRevision previous, AuditEntry audit, CancellationToken cancellationToken);
}
