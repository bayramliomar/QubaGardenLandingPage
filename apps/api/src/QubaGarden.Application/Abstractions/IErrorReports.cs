namespace QubaGarden.Application.Abstractions;

/// <param name="Id">Silmək üçün.</param>
/// <param name="Service">Hansı proqramda baş verib.</param>
public sealed record ErrorReport(string Id, string Service, string Text, DateTimeOffset OccurredAt);

/// <summary>Proqramların yazdığı, hələ bildirilməmiş xətalar.</summary>
public interface IErrorReports
{
    Task<IReadOnlyList<ErrorReport>> GetPendingAsync(CancellationToken cancellationToken);

    void Remove(IEnumerable<ErrorReport> reports);
}

/// <summary>Serverdəki proqramların işləyib-işləmədiyini yoxlayır.</summary>
public interface IServiceProbe
{
    /// <summary>Ad → cavab verir.</summary>
    Task<IReadOnlyDictionary<string, bool>> CheckAsync(CancellationToken cancellationToken);

    /// <summary>Saytın söndürülə bilən imkanı → açıqdır; <c>null</c> — cavab gəlmədi.</summary>
    Task<IReadOnlyDictionary<string, bool?>> GetFeaturesAsync(CancellationToken cancellationToken);
}
