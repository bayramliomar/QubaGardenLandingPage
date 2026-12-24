using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Export;

/// <summary>Bir platformaya göndəriləcək ixrac təqvimi.</summary>
/// <param name="Unit">Hansı bölmənin feed-i.</param>
/// <param name="Target">Feed-i oxuyacaq platforma.</param>
/// <param name="Window">Hesablamanın aparıldığı aralıq.</param>
/// <param name="BusyRanges">Dolu aralıqlar — hədəfin öz blokları çıxarılmış.</param>
public sealed record ChannelFeed(
    UnitId Unit,
    Channel Target,
    DateRange Window,
    IReadOnlyList<DateRange> BusyRanges);

/// <summary>
/// Hədəf platforma üçün ixrac təqvimini qurur.
/// </summary>
/// <remarks>
/// Süzgəcin özü <see cref="ExportFeedBuilder"/>-dədir (ADR-0004). Bu sinif
/// yalnız lazımi blokları yükləyir.
/// </remarks>
public sealed class BuildChannelFeed(IBlockReader blocks, TimeProvider timeProvider)
{
    private readonly IBlockReader _blocks = blocks ?? throw new ArgumentNullException(nameof(blocks));

    public async Task<ChannelFeed> ExecuteAsync(
        UnitId unit,
        Channel target,
        DateRange window,
        CancellationToken cancellationToken = default)
    {
        var sources = UnitHierarchy.OccupancySources(unit);
        var loaded = await _blocks.GetBlocksAsync(sources, window, cancellationToken).ConfigureAwait(false);

        var now = timeProvider.GetUtcNow();

        return new ChannelFeed(unit, target, window, ExportFeedBuilder.Build(unit, target, [.. loaded.Where(block => block.IsPublished(now))]));
    }
}
