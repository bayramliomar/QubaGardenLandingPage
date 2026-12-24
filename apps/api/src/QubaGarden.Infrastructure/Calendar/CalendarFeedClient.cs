using System.Net;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Channels;

namespace QubaGarden.Infrastructure.Calendar;

/// <summary>Platformanın iCal feed-ini HTTPS ilə çəkir.</summary>
/// <remarks>
/// Retry və cəhd başına timeout <c>DependencyInjection</c>-da qurulur, redirect orada söndürülür.
/// Xəta mətnlərində feed ünvanı olmur.
/// </remarks>
internal sealed class CalendarFeedClient(HttpClient httpClient, FeedUrlProvider urls) : ICalendarFeedClient
{
    /// <summary>Bütün cəhdlər və cavab gövdəsinin oxunması üçün ümumi hədd.</summary>
    private static readonly TimeSpan TotalTimeout = TimeSpan.FromSeconds(60);

    /// <inheritdoc />
    public async Task<string> FetchAsync(ChannelListing listing, CancellationToken cancellationToken)
    {
        var url = urls.GetImportUrl(listing);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TotalTimeout);

        string body;

        try
        {
            using var response = await httpClient.GetAsync(url, timeout.Token).ConfigureAwait(false);

            if (response.StatusCode != HttpStatusCode.OK)
            {
                throw new HttpRequestException(
                    $"Feed HTTP {(int)response.StatusCode} qaytardı.", inner: null, response.StatusCode);
            }

            body = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException error) when (!cancellationToken.IsCancellationRequested)
        {
            // Bizim timeout-dur, proqramın dayandırılması deyil — uğursuz çəkiliş sayılmalıdır.
            throw new TimeoutException("Feed vaxtında cavab vermədi.", error);
        }

        EnsureCompleteCalendar(body);
        return body;
    }

    /// <summary>
    /// HTTP 200 kifayət deyil: giriş səhifəsi, boş və ya yarımçıq cavab da 200 ola bilər.
    /// Belə cavab "rezervasiya yoxdur" kimi oxunsaydı, dolu günlər açılardı.
    /// </summary>
    private static void EnsureCompleteCalendar(string body)
    {
        var text = body.AsSpan().Trim().TrimStart('\uFEFF');

        if (!text.StartsWith("BEGIN:VCALENDAR", StringComparison.OrdinalIgnoreCase)
            || !text.EndsWith("END:VCALENDAR", StringComparison.OrdinalIgnoreCase))
        {
            throw new FormatException("Feed cavabı tam iCal təqvimi deyil.");
        }
    }
}
