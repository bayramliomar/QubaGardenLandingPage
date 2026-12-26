using QubaGarden.Domain.Common;

namespace QubaGarden.Application.Abstractions;

/// <summary>Sahibkarın öz girişləri — yalnız panel.</summary>
public interface IOwnerVisits
{
    /// <summary>Ünvanı sahibkarınkı kimi yazır və <paramref name="since"/>-dən sonrakı girişlərini saydan çıxarır.</summary>
    Task MarkAsync(string address, DateTimeOffset now, DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>Saydan çıxarılmış girişlər.</summary>
    Task<int> CountOwnerAsync(DateRange days, CancellationToken cancellationToken);
}
