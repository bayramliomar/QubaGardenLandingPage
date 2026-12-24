using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Abstractions;

/// <summary>Bir platforma təqviminin son uğurlu oxunması.</summary>
public sealed record FeedStatus(Channel Channel, UnitId Unit, DateTimeOffset? LastSyncedAt);

/// <summary>Xəbərdarlıq üçün lazım olanlar — yalnız oxumaq, sirsiz sütunlar.</summary>
public interface IAlertSource
{
    /// <summary><paramref name="after"/>-dan sonra, <paramref name="until"/> daxil olmaqla, köhnədən yeniyə.</summary>
    Task<IReadOnlyList<AuditEntry>> GetEventsAsync(
        IReadOnlyCollection<string> actions, DateTimeOffset after, DateTimeOffset until, CancellationToken cancellationToken);

    Task<IReadOnlyList<FeedStatus>> GetFeedsAsync(CancellationToken cancellationToken);
}
