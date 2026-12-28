using Microsoft.EntityFrameworkCore;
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

    // Təkrar sətir burada adi haldır: EF ilə yazılsaydı, hər dəfə log-a xəta düşər və bot sahibkara xəbərdarlıq göndərərdi.
    public async Task<bool> AddAsync(SiteVisit visit, CancellationToken cancellationToken) =>
        await context.Database.ExecuteSqlAsync(
            $"""
            insert into site_visits (id, started_at, day, country, address, is_new_person, is_owner, seconds, actions, steps)
            values ({visit.Id}, {visit.StartedAt}, {visit.Day}, {visit.Country}, {visit.Address}, {visit.IsNewPerson}, {visit.IsOwner}, {visit.Seconds}, {visit.Actions}, {visit.Steps})
            on conflict (id) do nothing
            """,
            cancellationToken).ConfigureAwait(false) > 0;

    public Task SaveAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);

    public Task ForgetAddressesAsync(DateTimeOffset before, CancellationToken cancellationToken) =>
        context.Visits
            .Where(v => v.Address != null && v.StartedAt < before)
            .ExecuteUpdateAsync(set => set.SetProperty(v => v.Address, (string?)null), cancellationToken);

    public Task ForgetOwnerAddressesAsync(DateTimeOffset before, CancellationToken cancellationToken) =>
        context.OwnerAddresses.Where(a => a.SeenAt < before).ExecuteDeleteAsync(cancellationToken);

    public async Task MarkAsync(string address, DateTimeOffset now, DateTimeOffset since, CancellationToken cancellationToken)
    {
        // Əvvəl ünvan: bu anda açılan giriş ikisindən birinə mütləq düşür. Panel açılanda bir neçə sorğu eyni anda gəlir.
        await context.Database.ExecuteSqlAsync(
            $"""
            insert into owner_addresses (address, seen_at) values ({address}, {now})
            on conflict (address) do update set seen_at = excluded.seen_at
            """,
            cancellationToken).ConfigureAwait(false);

        await context.Visits
            .Where(v => v.Address == address && v.StartedAt >= since && !v.IsOwner)
            .ExecuteUpdateAsync(set => set.SetProperty(v => v.IsOwner, true), cancellationToken)
            .ConfigureAwait(false);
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

    public async Task<IReadOnlyList<StoredJourney>> GetJourneysAsync(DateRange days, int count, CancellationToken cancellationToken) =>
        await In(days)
            .OrderByDescending(v => v.StartedAt)
            .Take(count)
            .Select(v => new StoredJourney(v.StartedAt, v.Country, v.Seconds, v.Actions, v.Steps))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    private IQueryable<SiteVisit> In(DateRange days) =>
        context.Visits.AsNoTracking().Where(v => !v.IsOwner && v.Day >= days.Start && v.Day < days.End);
}
