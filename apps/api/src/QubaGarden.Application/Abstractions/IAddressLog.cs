using QubaGarden.Domain.Audit;

namespace QubaGarden.Application.Abstractions;

/// <summary>İnternet ünvanlarının tarixçədəki izi. Panel və bot istifadə edir.</summary>
public interface IAddressLog
{
    /// <summary>Verilən hadisələr, köhnədən yeniyə. <paramref name="client"/> <c>null</c>-dursa, bütün ünvanlar.</summary>
    Task<IReadOnlyList<AuditEntry>> GetAsync(
        string? client, IReadOnlyCollection<string> actions, DateTimeOffset since, CancellationToken cancellationToken);

    Task AddAsync(AuditEntry entry, CancellationToken cancellationToken);
}
