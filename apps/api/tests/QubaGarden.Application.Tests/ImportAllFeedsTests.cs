using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Import;
using QubaGarden.Application.Tests.Support;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;
using Shouldly;
using Xunit;

namespace QubaGarden.Application.Tests;

/// <summary>Bir dövrə bütün elanları oxuyur və birinin xətası digərlərinə keçmir.</summary>
public sealed class ImportAllFeedsTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly ChannelListing Airbnb =
        ChannelListing.Create(Channel.Airbnb, UnitId.Floor1, "a", Now);

    private static readonly ChannelListing Booking =
        ChannelListing.Create(Channel.Booking, UnitId.Floor1, "b", Now);

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class FeedClient(Func<ChannelListing, string> fetch) : ICalendarFeedClient
    {
        public Task<string> FetchAsync(ChannelListing listing, CancellationToken cancellationToken) =>
            Task.FromResult(fetch(listing));
    }

    private sealed class EmptyParser : IIcsParser
    {
        public IReadOnlyList<ImportedEvent> Parse(string ics) => [];

        public IReadOnlyList<DateRange> ParseClosures(string ics) => [];
    }

    private sealed class BrokenBlockReader : IBlockReader
    {
        public Task<IReadOnlyList<CalendarBlock>> GetBlocksAsync(
            IReadOnlyCollection<UnitId> units, DateRange window, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("baza əlçatmazdır");
    }

    private static ImportAllFeeds UseCase(IBlockReader blocks, Func<ChannelListing, string> fetch) =>
        new(
            new FakeChannelListingReader(Airbnb, Booking),
            new ImportChannelFeed(blocks, new FeedClient(fetch), new EmptyParser()),
            new ApplyImport(new FakeSyncWriter(), new RemovalGuard(), new FixedTime()),
            new FixedTime());

    [Fact]
    public async Task Bir_kanalin_xetasi_digerini_dayandirmir()
    {
        var useCase = UseCase(
            new FakeBlockReader(),
            listing => listing.Channel == Channel.Airbnb ? throw new HttpRequestException("503") : "ics");

        var outcomes = await useCase.ExecuteAsync();

        outcomes.Count.ShouldBe(2);
        outcomes.Single(o => o.Channel == Channel.Airbnb).Succeeded.ShouldBeFalse();
        outcomes.Single(o => o.Channel == Channel.Booking).Succeeded.ShouldBeTrue();
    }

    [Fact]
    public async Task Baza_xetasi_ugursuz_netice_kimi_qeyd_olunur()
    {
        var outcomes = await UseCase(new BrokenBlockReader(), _ => "ics").ExecuteAsync();

        outcomes.Count.ShouldBe(2);
        outcomes.ShouldAllBe(outcome => !outcome.Succeeded && outcome.Plan == null);
    }

    [Fact]
    public async Task Dayandirma_xeta_kimi_udulmur()
    {
        var useCase = UseCase(new FakeBlockReader(), _ => throw new OperationCanceledException());

        await Should.ThrowAsync<OperationCanceledException>(() => useCase.ExecuteAsync());
    }

    [Fact]
    public async Task Pencere_otuz_gun_evvelden_iki_il_sonraya_qederdir()
    {
        var blocks = new FakeBlockReader();

        await UseCase(blocks, _ => "ics").ExecuteAsync();

        blocks.Calls[0].Window.ShouldBe(new DateRange(new DateOnly(2026, 12, 2), new DateOnly(2028, 12, 31)));
    }

    [Fact]
    public void Ardicil_ugursuzluq_sayilir_ve_ugurla_sifirlanir()
    {
        var tracker = new FailureTracker();
        var failure = ImportOutcome.Failure(Airbnb, "xəta");
        var success = new ImportOutcome(Channel.Airbnb, UnitId.Floor1, Plan: null, Error: null, EventsRead: 0);

        tracker.Record(failure).ShouldBe(1);
        tracker.Record(failure).ShouldBe(2);
        tracker.Record(ImportOutcome.Failure(Booking, "xəta")).ShouldBe(1, "hər elan ayrıca sayılır");
        tracker.Record(failure).ShouldBe(3);
        tracker.Record(success).ShouldBe(0);
        tracker.Record(failure).ShouldBe(1);
    }
}
