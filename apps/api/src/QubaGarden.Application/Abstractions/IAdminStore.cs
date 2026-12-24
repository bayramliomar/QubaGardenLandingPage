using QubaGarden.Domain.Admin;
using QubaGarden.Domain.Audit;

namespace QubaGarden.Application.Abstractions;

/// <summary>Panel hesabı və açıq girişlər.</summary>
public interface IAdminStore
{
    Task<AdminAccount?> GetAccountAsync(CancellationToken cancellationToken);

    void Add(AdminAccount account);

    void Add(AdminSession session);

    Task<AdminSession?> FindSessionAsync(string tokenHash, CancellationToken cancellationToken);

    void Remove(AdminSession session);

    /// <summary>Bütün cihazlardakı girişləri silir (növbəti <see cref="SaveAsync"/> ilə).</summary>
    Task RemoveAllSessionsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// <c>false</c> — hesab paralel sorğu ilə dəyişib və heç nə yazılmayıb. Cəhd sayğacını
    /// eyni anda çoxlu sorğu göndərməklə aldatmağın qarşısını alır.
    /// </summary>
    Task<bool> SaveAsync(AuditEntry? audit, CancellationToken cancellationToken);
}

/// <summary>Son dəyişikliklər siyahısı.</summary>
public interface IAuditReader
{
    Task<IReadOnlyList<AuditEntry>> GetLatestAsync(int count, CancellationToken cancellationToken);
}
