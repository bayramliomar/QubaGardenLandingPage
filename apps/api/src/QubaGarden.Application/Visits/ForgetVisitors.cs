using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Visits;

namespace QubaGarden.Application.Visits;

/// <summary>30 gündən köhnə girişlərin və 7 gündür paneldə görünməyən sahibkarın internet ünvanını silir; saylar qalır.</summary>
public sealed class ForgetVisitors(IVisitStore store, TimeProvider timeProvider)
{
    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        await store.ForgetAddressesAsync(now - SiteVisit.AddressLifetime, cancellationToken).ConfigureAwait(false);
        await store.ForgetOwnerAddressesAsync(now - OwnerAddress.Window, cancellationToken).ConfigureAwait(false);
    }
}
