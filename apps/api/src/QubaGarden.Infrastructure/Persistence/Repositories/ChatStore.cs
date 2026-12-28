using Microsoft.EntityFrameworkCore;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Chat;

namespace QubaGarden.Infrastructure.Persistence.Repositories;

internal sealed class ChatStore(QubaGardenDbContext context) : IChatStore, IChatReader, IChatTotals, IAssistantNotesStore
{
    public Task<Conversation?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        context.Conversations
            .Include(c => c.Messages.OrderBy(m => m.SentAt).ThenBy(m => m.Id))
            .SingleOrDefaultAsync(c => c.Id == id, cancellationToken);

    public void Add(Conversation conversation) => context.Conversations.Add(conversation);

    public Task SaveAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);

    public Task<int> CountQuestionsAsync(string? address, DateTimeOffset since, CancellationToken cancellationToken) =>
        context.Conversations
            .Where(c => address == null || c.Address == address)
            .SelectMany(c => c.Messages)
            .CountAsync(m => m.IsGuest && m.SentAt >= since, cancellationToken);

    public Task<decimal> GetCostAsync(CancellationToken cancellationToken) =>
        context.Conversations.SumAsync(c => c.Cost, cancellationToken);

    public Task<int> CountAsync(DateTimeOffset since, CancellationToken cancellationToken) =>
        context.Conversations.CountAsync(c => c.StartedAt >= since, cancellationToken);

    public Task DeleteStartedBeforeAsync(DateTimeOffset before, CancellationToken cancellationToken) =>
        context.Conversations.Where(c => c.StartedAt < before).ExecuteDeleteAsync(cancellationToken);

    public async Task<IReadOnlyList<PastConversation>> GetLatestAsync(int count, CancellationToken cancellationToken) =>
        await context.Conversations.AsNoTracking()
            .OrderByDescending(c => c.StartedAt)
            .Take(count)
            .Select(c => new PastConversation(c.Id, c.StartedAt, c.Messages.OrderBy(m => m.SentAt).ThenBy(m => m.Id).ToList()))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    public Task<AssistantNotes> GetNotesAsync(CancellationToken cancellationToken) =>
        context.AssistantNotes.SingleAsync(cancellationToken);

    public async Task<bool> SaveAsync(AuditEntry audit, CancellationToken cancellationToken)
    {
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
