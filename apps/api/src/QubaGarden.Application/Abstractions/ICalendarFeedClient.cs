using QubaGarden.Domain.Channels;

namespace QubaGarden.Application.Abstractions;

/// <summary>Platformanın iCal feed-ini çəkir.</summary>
/// <remarks>
/// <para>
/// Tətbiq <c>Infrastructure</c> qatındadır: host allowlist, timeout, Polly retry
/// orada tətbiq olunur. <c>Application</c> nə HTTP, nə URL görür — feed ünvanı
/// sirrdir və elanın içində qalır.
/// </para>
/// <para>
/// <b>Uğursuzluqda istisna atır.</b> Boş nəticə qaytarmır: boş feed "hər şey ləğv
/// olundu" deməkdir, şəbəkə xətası isə yox. İkisini qarışdırmaq dolu günləri açar.
/// </para>
/// </remarks>
public interface ICalendarFeedClient
{
    Task<string> FetchAsync(ChannelListing listing, CancellationToken cancellationToken);
}
