using Microsoft.EntityFrameworkCore;
using Npgsql;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Visits;

namespace QubaGarden.Infrastructure.Persistence.Repositories;

internal sealed class VisitStore(QubaGardenDbContext context) : IVisitStore, IVisitReader, IOwnerVisits
{
    public Task<SiteVisit?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        context.Visits.SingleOrDefaultAsync(v => v.Id == id, cancellationToken);

    public Task<int> CountAsync(DateOnly day, CancellationToken cancellationToken) =>
        context.Visits.CountAsync(v => v.Day == day, cancellationToken);

    public Task<bool> IsKnownAsync(DateOnly day, string address, CancellationToken cancellationToken) =>
        context.Visits.AnyAsync(v => v.Day == day && v.Address == address, cancellationToken);

    public Task<bool> IsOwnerAsync(string address, DateTimeOffset since, CancellationToken cancellationToken) =>
        context.OwnerAddresses.AnyAsync(a => a.Address == address && a.SeenAt >= since, cancellationToken);

    public void Add(SiteVisit visit) => context.Visits.Add(visit);

    public async Task<bool> SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            context.ChangeTracker.Clear();
            return false;
        }
    }

    public Task ForgetAddressesAsync(DateTimeOffset before, CancellationToken cancellationToken) =>
        context.Visits
            .Where(v => v.Address != null && v.StartedAt < before)
            .ExecuteUpdateAsync(set => set.SetProperty(v => v.Address, (string?)null), cancellationToken);

    public Task ForgetOwnerAddressesAsync(DateTimeOffset before, CancellationToken cancellationToken) =>
        context.OwnerAddresses.Where(a => a.SeenAt < before).ExecuteDeleteAsync(cancellationToken);

    public async Task MarkAsync(string address, DateTimeOffset now, DateTimeOffset since, CancellationToken cancellationToken)
    {
        // Əvvəl ünvan: bu anda açılan giriş ikisindən birinə mütləq düşür.
        if (await SeeAgainAsync().ConfigureAwait(false) == 0)
        {
            context.OwnerAddresses.Add(OwnerAddress.See(address, now));
            // Panel açılanda bir neçə sorğu eyni anda gəlir, birinci yazan qalır.
            await SaveAsync(cancellationToken).ConfigureAwait(false);
        }

        await context.Visits
            .Where(v => v.Address == address && v.StartedAt >= since && !v.IsOwner)
            .ExecuteUpdateAsync(set => set.SetProperty(v => v.IsOwner, true), cancellationToken)
            .ConfigureAwait(false);

        Task<int> SeeAgainAsync() => context.OwnerAddresses
            .Where(a => a.Address == address)
            .ExecuteUpdateAsync(set => set.SetProperty(a => a.SeenAt, now), cancellationToken);
    }

    public Task<int> CountOwnerAsync(DateRange days, CancellationToken cancellationToken) =>
        context.Visits.CountAsync(v => v.IsOwner && v.Day >= days.Start && v.Day < days.End, cancellationToken);

    public Task<DateOnly?> GetFirstDayAsync(CancellationToken cancellationToken) =>
        context.Visits.MinAsync(v => (DateOnly?)v.Day, cancellationToken);

    public async Task<VisitTotals> GetTotalsAsync(DateRange days, CancellationToken cancellationToken)
    {
        var totals = await In(days)
            .GroupBy(_ => 1)
            .Select(all => new { People = all.Count(v => v.IsNewPerson), Visits = all.Count(), Seconds = all.Average(v => v.Seconds) })
            .SingleOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return totals is null ? new VisitTotals(0, 0, 0) : new VisitTotals(totals.People, totals.Visits, (int)Math.Round(totals.Seconds));
    }

    public async Task<IReadOnlyList<VisitDay>> GetDaysAsync(DateRange days, CancellationToken cancellationToken) =>
        await In(days)
            .GroupBy(v => v.Day)
            .OrderBy(day => day.Key)
            .Select(day => new VisitDay(day.Key, day.Count(v => v.IsNewPerson)))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    public async Task<IReadOnlyList<VisitCount>> GetCountriesAsync(DateRange days, CancellationToken cancellationToken) =>
        await In(days)
            .Where(v => v.IsNewPerson)
            .GroupBy(v => v.Country)
            .OrderByDescending(country => country.Count())
            .ThenBy(country => country.Key)
            .Select(country => new VisitCount(country.Key, country.Count()))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    public async Task<IReadOnlyList<VisitCount>> GetActionsAsync(DateRange days, CancellationToken cancellationToken) =>
        await In(days)
            .SelectMany(v => v.Actions)
            .GroupBy(action => action)
            .OrderByDescending(action => action.Count())
            .ThenBy(action => action.Key)
            .Select(action => new VisitCount(action.Key, action.Count()))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    public async Task<IReadOnlyList<StoredVisit>> GetVisitsAsync(
        DateRange days, string? country, int count, CancellationToken cancellationToken)
    {
        var visits = In(days);
        if (country is not null)
        {
            var code = country.Length == 0 ? null : country;
            visits = visits.Where(v => v.Country == code);
        }

        return await visits
            .OrderByDescending(v => v.StartedAt)
            .Take(count)
            .Select(v => new StoredVisit(v.Id, v.StartedAt, v.Country, v.Address, v.Seconds, v.Actions, v.Steps))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private IQueryable<SiteVisit> In(DateRange days) =>
        context.Visits.AsNoTracking().Where(v => !v.IsOwner && v.Day >= days.Start && v.Day < days.End);
}
