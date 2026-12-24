using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Export;

/// <summary>İxrac sorğusunun nəticəsi.</summary>
public enum ExportFeedStatus
{
    /// <summary>Təqvim hazırdır.</summary>
    Ready,

    /// <summary>Token tanınmır və ya başqa bölməyə aiddir.</summary>
    NotFound,

    /// <summary>Hələ bütün platformalar oxunmayıb — təqvim natamam olardı.</summary>
    NotReady,
}

/// <param name="Status">Nəticə.</param>
/// <param name="Ics">Təqvim mətni; yalnız <see cref="ExportFeedStatus.Ready"/> olanda.</param>
public sealed record ExportFeedResult(ExportFeedStatus Status, string? Ics = null);

/// <summary>Tokenə görə platformanın təqvimini verir.</summary>
/// <remarks>
/// Natamam təqvim <b>göndərilmir</b>: platforma çatışmayan rezervasiyanı "gün boşdur" kimi
/// oxuyub satardı. Xəta alanda isə əlindəki son təqvimi saxlaya bilər.
/// </remarks>
public sealed class GetExportFeed(
    IChannelListingReader listings,
    BuildChannelFeed buildFeed,
    IIcsWriter writer,
    TimeProvider timeProvider)
{
    private const int DaysAhead = 730;

    public async Task<ExportFeedResult> ExecuteAsync(
        UnitId unit,
        string token,
        CancellationToken cancellationToken = default)
    {
        var listing = await listings.FindByExportTokenAsync(token, cancellationToken).ConfigureAwait(false);
        if (listing is null || !listing.IsActive || listing.Unit != unit)
        {
            return new ExportFeedResult(ExportFeedStatus.NotFound);
        }

        var active = await listings.GetActiveAsync(cancellationToken).ConfigureAwait(false);
        if (active.Any(source => source.LastSyncedAt is null))
        {
            return new ExportFeedResult(ExportFeedStatus.NotReady);
        }

        var now = timeProvider.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);

        // Bir gün geri: saat qurşağına görə platformada hələ dünən ola bilər.
        var window = new DateRange(today.AddDays(-1), today.AddDays(DaysAhead));
        var feed = await buildFeed
            .ExecuteAsync(unit, listing.Channel, window, cancellationToken)
            .ConfigureAwait(false);

        return new ExportFeedResult(ExportFeedStatus.Ready, writer.Write(feed, now));
    }
}
