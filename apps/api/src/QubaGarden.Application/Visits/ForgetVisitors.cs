using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Visits;

namespace QubaGarden.Application.Visits;

/// <summary>30 gündən köhnə girişlərin internet ünvanını silir; saylar qalır.</summary>
public sealed class ForgetVisitors(IVisitStore store, TimeProvider timeProvider)
{
    public Task ExecuteAsync(CancellationToken cancellationToken = default) =>
        store.ForgetAddressesAsync(timeProvider.GetUtcNow() - SiteVisit.AddressLifetime, cancellationToken);
}
