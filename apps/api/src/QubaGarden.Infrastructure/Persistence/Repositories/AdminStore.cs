using Microsoft.EntityFrameworkCore;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Admin;
using QubaGarden.Domain.Audit;

namespace QubaGarden.Infrastructure.Persistence.Repositories;

internal sealed class AdminStore(QubaGardenDbContext context) : IAdminStore, IAuditReader
{
    public Task<AdminAccount?> GetAccountAsync(CancellationToken cancellationToken) =>
        context.AdminAccounts.OrderBy(a => a.Id).FirstOrDefaultAsync(cancellationToken);

    public void Add(AdminAccount account) => context.AdminAccounts.Add(account);

    public void Add(AdminSession session) => context.AdminSessions.Add(session);

    public Task<AdminSession?> FindSessionAsync(string tokenHash, CancellationToken cancellationToken) =>
        context.AdminSessions.SingleOrDefaultAsync(s => s.TokenHash == tokenHash, cancellationToken);

    public void Remove(AdminSession session) => context.AdminSessions.Remove(session);

    public async Task RemoveAllSessionsAsync(CancellationToken cancellationToken) =>
        context.AdminSessions.RemoveRange(await context.AdminSessions.ToListAsync(cancellationToken).ConfigureAwait(false));

    public async Task<bool> SaveAsync(AuditEntry? audit, CancellationToken cancellationToken)
    {
        if (audit is not null)
        {
            context.AuditLog.Add(audit);
        }

        try
        {
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            context.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<IReadOnlyList<AuditEntry>> GetLatestAsync(int count, CancellationToken cancellationToken) =>
        await context.AuditLog.AsNoTracking()
            .OrderByDescending(entry => entry.OccurredAt)
            .Take(count)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
}
