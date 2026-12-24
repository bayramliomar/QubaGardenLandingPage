using Microsoft.Extensions.Configuration;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Units;

namespace QubaGarden.Infrastructure.Calendar;

/// <summary>
/// Elanın iCal ünvanını konfiqurasiyadan oxuyur: <c>Channels:{Channel}:{Unit}:ImportUrl</c>.
/// </summary>
/// <remarks>
/// Ünvan sirrdir. Onu oxuyan yeganə yer buradır — vault-a keçiddə yalnız bu sinif dəyişir.
/// Xəta mətnləri açarın adını göstərir, dəyərini heç vaxt.
/// </remarks>
internal sealed class FeedUrlProvider(IConfiguration configuration)
{
    /// <summary>CLAUDE.md-dəki siyahı. Yeni host sahibkar təsdiqi tələb edir.</summary>
    private static readonly HashSet<string> AllowedHosts =
        new(StringComparer.OrdinalIgnoreCase) { "www.airbnb.com", "ical.booking.com", "www.vrbo.com" };

    public Uri GetImportUrl(ChannelListing listing)
    {
        ArgumentNullException.ThrowIfNull(listing);

        // Mühit dəyişənlərində bütün ev "Whole" adlanır — proxy (api/_feeds.js) ilə eyni ad.
        var unit = listing.Unit == UnitId.WholeHouse ? "Whole" : listing.Unit.ToString();
        var key = $"Channels:{listing.Channel}:{unit}:ImportUrl";
        var value = configuration[key];

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"{key} təyin edilməyib.");
        }

        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var url)
            || url.Scheme != Uri.UriSchemeHttps
            || !url.IsDefaultPort
            || !AllowedHosts.Contains(url.Host))
        {
            throw new InvalidOperationException($"{key} icazəli HTTPS ünvanı deyil.");
        }

        return url;
    }
}
