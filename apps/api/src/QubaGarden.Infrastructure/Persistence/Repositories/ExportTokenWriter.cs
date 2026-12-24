using Microsoft.EntityFrameworkCore;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Units;

namespace QubaGarden.Infrastructure.Persistence.Repositories;

/// <summary>İxrac tokeni yaradır və hash-ini yazır.</summary>
internal sealed class ExportTokenWriter(QubaGardenDbContext context, TimeProvider timeProvider) : IExportTokenWriter
{
    /// <inheritdoc />
    public async Task<string> IssueAsync(Channel channel, UnitId unit, CancellationToken cancellationToken)
    {
        var listing = await context.Listings
            .SingleOrDefaultAsync(l => l.Channel == channel && l.Unit == unit, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException($"{channel} / {unit} elanı yoxdur.");

        var token = ExportTokens.Create();
        listing.AssignExportToken(ExportTokens.Hash(token));

        context.AuditLog.Add(AuditEntry.Record(
            "export_token.issued", "system", channel.ToString(), timeProvider.GetUtcNow(), unit));

        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return token;
    }
}
