using QubaGarden.Application.Export;
using QubaGarden.Application.Tests.Support;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;
using Shouldly;
using Xunit;

namespace QubaGarden.Application.Tests;

public sealed class BuildChannelFeedTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly DateRange January =
        new(new DateOnly(2027, 1, 1), new DateOnly(2027, 2, 1));

    private static DateRange R(int start, int end) =>
        new(new DateOnly(2027, 1, start), new DateOnly(2027, 1, end));

    private static CalendarBlock Block(UnitId unit, DateRange range, Channel channel) =>
        CalendarBlock.CreateImported(unit, range, channel, $"uid-{unit}-{channel}-{range}", Now);

    [Fact]
    public async Task Hedefin_oz_bloku_feede_dusmur()
    {
        var reader = new FakeBlockReader(Block(UnitId.Floor1, R(10, 12), Channel.Airbnb));

        var feed = await new BuildChannelFeed(reader, new Clock(Now.AddDays(1))).ExecuteAsync(UnitId.Floor1, Channel.Airbnb, January);

        feed.Unit.ShouldBe(UnitId.Floor1);
        feed.Target.ShouldBe(Channel.Airbnb);
        feed.BusyRanges.ShouldBeEmpty();
    }

    [Fact]
    public async Task Basqa_platformanin_bloku_feede_dusur()
    {
        var reader = new FakeBlockReader(Block(UnitId.Floor1, R(10, 12), Channel.Airbnb));

        var feed = await new BuildChannelFeed(reader, new Clock(Now.AddDays(1))).ExecuteAsync(UnitId.Floor1, Channel.Booking, January);

        feed.BusyRanges.ShouldBe([R(10, 12)]);
    }

    [Fact]
    public async Task Manual_blok_her_platformaya_gedir()
    {
        var manual = CalendarBlock.CreateManual(UnitId.Floor1, R(10, 12), "admin", Now);
        var reader = new FakeBlockReader(manual);

        var feed = await new BuildChannelFeed(reader, new Clock(Now.AddDays(1))).ExecuteAsync(UnitId.Floor1, Channel.Airbnb, January);

        feed.BusyRanges.ShouldBe([R(10, 12)]);
    }

    [Fact]
    public async Task Qardas_bolmenin_bloklari_yuklenmir()
    {
        var reader = new FakeBlockReader();

        await new BuildChannelFeed(reader, new Clock(Now.AddDays(1))).ExecuteAsync(UnitId.Floor1, Channel.Airbnb, January);

        reader.Calls.ShouldHaveSingleItem();
        reader.Calls[0].Units.ShouldNotContain(UnitId.Floor2);
    }

    [Fact]
    public async Task Direct_ucun_feed_qurulmur()
    {
        var reader = new FakeBlockReader();
        var useCase = new BuildChannelFeed(reader, new Clock(Now.AddDays(1)));

        await Should.ThrowAsync<DomainException>(
            () => useCase.ExecuteAsync(UnitId.Floor1, Channel.Direct, January));
    }

    [Fact]
    public void Reader_olmadan_qurulmur()
    {
        Should.Throw<ArgumentNullException>(() => new BuildChannelFeed(null!, TimeProvider.System));
    }

    [Fact]
    public async Task Panelden_baglanan_gun_bir_deqiqe_sonra_platformaya_gedir()
    {
        var reader = new FakeBlockReader(CalendarBlock.CreateManual(UnitId.Floor1, R(10, 12), "admin", Now));

        var early = await new BuildChannelFeed(reader, new Clock(Now.AddSeconds(59))).ExecuteAsync(UnitId.Floor1, Channel.Airbnb, January);
        var later = await new BuildChannelFeed(reader, new Clock(Now.AddSeconds(60))).ExecuteAsync(UnitId.Floor1, Channel.Airbnb, January);

        early.BusyRanges.ShouldBeEmpty();
        later.BusyRanges.ShouldBe([R(10, 12)]);
    }

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
