using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Alerts;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Units;
using Shouldly;

namespace QubaGarden.Application.Tests;

/// <summary>Dolan gün digər platformalarda da dərhal bağlansın deyə xatırlatma.</summary>
public sealed class RemindRefreshTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 8, 0, 0, TimeSpan.Zero);

    private static readonly RefreshPage[] Pages =
    [
        new(Channel.Airbnb, [UnitId.Floor1], new Uri("https://misal.az/airbnb1")),
        new(Channel.Airbnb, [UnitId.Floor2], new Uri("https://misal.az/airbnb2")),
        new(Channel.Booking, [UnitId.Floor1, UnitId.Floor2], new Uri("https://misal.az/booking")),
        new(Channel.Vrbo, [UnitId.Floor1], new Uri("https://misal.az/vrbo")),
    ];

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Time { get; set; } = Now;

        public override DateTimeOffset GetUtcNow() => Time;
    }

    private sealed class Source : IAlertSource
    {
        public List<AuditEntry> Events { get; } = [];

        public Task<IReadOnlyList<AuditEntry>> GetEventsAsync(
            IReadOnlyCollection<string> actions, DateTimeOffset after, DateTimeOffset until, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AuditEntry>>(
                [.. Events.Where(e => actions.Contains(e.Action) && e.OccurredAt > after && e.OccurredAt <= until)]);

        public Task<IReadOnlyList<FeedStatus>> GetFeedsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<FeedStatus>>([]);
    }

    private readonly Clock _clock = new();
    private readonly Source _source = new();

    private void Add(string action, string details, string actor, UnitId unit, int afterSeconds = 0) =>
        _source.Events.Add(AuditEntry.Record(action, actor, details, Now.AddSeconds(afterSeconds), unit));

    /// <summary>Bot kimi hər 30 saniyədən bir yoxlayır.</summary>
    private async Task<List<(int Second, RefreshReminder Reminder)>> RunAsync(int seconds = 180)
    {
        var remind = new RemindRefresh(_source, Pages, _clock);
        DateTimeOffset? until = Now.AddSeconds(-30);
        List<(int, RefreshReminder)> sent = [];

        for (var second = 0; second <= seconds; second += 30)
        {
            _clock.Time = Now.AddSeconds(second);
            (var reminder, until) = await remind.ExecuteAsync(until);
            if (reminder is not null)
            {
                sent.Add((second, reminder));
            }
        }

        return sent;
    }

    [Theory]
    [InlineData("Booking", UnitId.Floor1, "Airbnb, 1-ci mərtəbə|VRBO, 1-ci mərtəbə")]
    [InlineData("Booking", UnitId.Floor2, "Airbnb, 2-ci mərtəbə")]
    [InlineData("Airbnb", UnitId.Floor1, "Booking.com|VRBO, 1-ci mərtəbə")]
    [InlineData("Airbnb", UnitId.WholeHouse, "Booking.com|VRBO, 1-ci mərtəbə")]
    [InlineData("Vrbo", UnitId.Floor1, "Airbnb, 1-ci mərtəbə|Booking.com")]
    public async Task Yalniz_gunu_hele_bilmeyen_platformalar_bir_defe_xatirladilir(string actor, UnitId unit, string expected)
    {
        Add("block.created", "2027-02-01..2027-02-03", actor, unit);

        var (second, reminder) = (await RunAsync()).ShouldHaveSingleItem();

        second.ShouldBe(30);
        string.Join('|', reminder.Buttons.Select(button => button.Text)).ShouldBe(expected);
        reminder.Text.ShouldContain("Giriş: 01.02.2027, Çıxış: 03.02.2027 (2 gecə)");
    }

    [Fact]
    public async Task Paneldeki_gun_platformalara_cixandan_sonra_xatirladilir()
    {
        Add("block.created", "Manual [2027-02-01, 2027-02-03) gizli qeyd", "admin", UnitId.WholeHouse);

        var (second, reminder) = (await RunAsync()).ShouldHaveSingleItem();

        second.ShouldBe(90);
        reminder.Buttons.Count.ShouldBe(4);
        reminder.Text.ShouldNotContain("gizli");
    }

    [Theory]
    [InlineData("block.undone")]
    [InlineData("block.removed")]
    public async Task Geri_alinan_gun_xatirladilmir(string action)
    {
        Add("block.created", "Manual [2027-02-01, 2027-02-03)", "admin", UnitId.Floor1);
        Add(action, "Manual [2027-02-01, 2027-02-03)", "admin", UnitId.Floor1, afterSeconds: 40);

        (await RunAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task Uzanan_qalma_xatirladilir_qisalan_ve_acilan_yox()
    {
        Add("block.removed", "2027-02-01..2027-02-05", "Booking", UnitId.Floor1);
        Add("block.created", "2027-02-01..2027-02-03", "Booking", UnitId.Floor1);
        Add("block.removed", "2027-03-01..2027-03-05", "Booking", UnitId.Floor1);
        Add("block.created", "2028-02-01..2028-06-28", "Booking", UnitId.Floor1);
        Add("block.removed", "2028-02-01..2028-06-27", "Booking", UnitId.Floor1);
        (await RunAsync()).ShouldBeEmpty();

        Add("block.removed", "2027-04-01..2027-04-02", "Booking", UnitId.Floor1);
        Add("block.created", "2027-04-01..2027-04-03", "Booking", UnitId.Floor1);
        (await RunAsync()).ShouldHaveSingleItem().Reminder.Text.ShouldContain("Çıxış: 03.04.2027");
    }

    [Fact]
    public async Task Ilk_ise_dusmede_kohne_gunler_xatirladilmir()
    {
        Add("block.created", "2027-02-01..2027-02-03", "Booking", UnitId.Floor1, afterSeconds: -60);

        var (reminder, until) = await new RemindRefresh(_source, Pages, _clock).ExecuteAsync(null);

        reminder.ShouldBeNull();
        until.ShouldBe(Now.AddSeconds(-5));
    }
}
