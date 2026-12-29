using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Alerts;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Units;
using Shouldly;

namespace QubaGarden.Application.Tests;

/// <summary>Botun sahibkara nə vaxt yazdığı.</summary>
public sealed class AlertTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 8, 0, 0, TimeSpan.Zero);

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Time { get; set; } = Now;

        public override DateTimeOffset GetUtcNow() => Time;
    }

    private sealed class Source : IAlertSource
    {
        public List<AuditEntry> Events { get; } = [];

        public DateTimeOffset? LastSyncedAt { get; set; } = Now;

        public Task<IReadOnlyList<AuditEntry>> GetEventsAsync(
            IReadOnlyCollection<string> actions, DateTimeOffset after, DateTimeOffset until, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AuditEntry>>(
                [.. Events.Where(e => actions.Contains(e.Action) && e.OccurredAt > after && e.OccurredAt <= until)]);

        public Task<IReadOnlyList<FeedStatus>> GetFeedsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<FeedStatus>>([new FeedStatus(Channel.Booking, UnitId.Floor1, LastSyncedAt)]);
    }

    private sealed class Errors : IErrorReports
    {
        private int _next;

        public List<ErrorReport> Pending { get; } = [];

        public void Add(string text) => Pending.Add(new ErrorReport($"{_next++}", "worker", text, Now));

        public Task<IReadOnlyList<ErrorReport>> GetPendingAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ErrorReport>>([.. Pending]);

        public void Remove(IEnumerable<ErrorReport> reports)
        {
            foreach (var report in reports.ToList())
            {
                Pending.Remove(report);
            }
        }
    }

    private sealed class Probe : IServiceProbe
    {
        public bool IsUp { get; set; } = true;

        public Task<IReadOnlyDictionary<string, bool>> CheckAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<string, bool>>(new Dictionary<string, bool> { ["api"] = IsUp });

        public Task<IReadOnlyDictionary<string, bool?>> GetFeaturesAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<string, bool?>>(new Dictionary<string, bool?> { ["chat"] = true, ["offer"] = false, ["yeni"] = null });
    }

    private readonly Clock _clock = new();
    private readonly Source _source = new();
    private readonly Errors _errors = new();
    private readonly Probe _probe = new();
    private readonly List<string> _sent = [];

    private Task Send(string text)
    {
        _sent.Add(text);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Giris_bir_defe_ve_Baki_vaxti_ile_bildirilir()
    {
        var find = new FindAlerts(_source, _clock);
        var state = find.Start();
        _source.Events.Add(AuditEntry.Record("admin.signed_in", "admin", "IP 1.2.3.4", Now));
        _source.Events.Add(AuditEntry.Record("content.updated", "admin", "Hero", Now));

        _clock.Time = Now.AddSeconds(30);
        var (messages, next) = await find.ExecuteAsync(state);

        messages.ShouldHaveSingleItem().Text.ShouldContain("10.01.2027 12:00\nIP 1.2.3.4");

        _clock.Time = Now.AddSeconds(60);
        (await find.ExecuteAsync(next)).Messages.ShouldBeEmpty();
    }

    [Fact]
    public async Task Bloklanan_unvan_bir_duyme_ile_acilir()
    {
        var find = new FindAlerts(_source, _clock);
        var state = find.Start();
        _source.Events.Add(AuditEntry.Record("admin.address_blocked", "system", "IP 203.0.113.5", Now));
        _clock.Time = Now.AddSeconds(30);

        var message = (await find.ExecuteAsync(state)).Messages.ShouldHaveSingleItem();

        message.Text.ShouldNotContain("/unblock");
        message.Buttons.ShouldHaveSingleItem().ShouldBe(new ActionButton("Aç: 203.0.113.5", "/unblock_203_0_113_5"));
    }

    private void AddBlock(string action, string details, string actor = "Booking", UnitId unit = UnitId.Floor1) =>
        _source.Events.Add(AuditEntry.Record(action, actor, details, Now, unit));

    private async Task<IReadOnlyList<string>> FindBlocksAsync()
    {
        var find = new FindAlerts(_source, _clock);
        var state = find.Start();
        _clock.Time = Now.AddSeconds(30);
        return [.. (await find.ExecuteAsync(state)).Messages.Select(message => message.Text)];
    }

    [Fact]
    public async Task Dolan_acilan_ve_deyisen_gunler_bildirilir()
    {
        AddBlock("block.created", "2027-02-01..2027-02-03");
        AddBlock("block.removed", "2027-03-01..2027-03-02", "Airbnb", UnitId.WholeHouse);
        AddBlock("block.removed", "2027-04-01..2027-04-03", "Vrbo", UnitId.Floor2);
        AddBlock("block.created", "2027-04-01..2027-04-05", "Vrbo", UnitId.Floor2);
        AddBlock("block.created", "Manual [2027-05-01, 2027-05-02) gizli qeyd", "admin");

        var text = (await FindBlocksAsync()).ShouldHaveSingleItem();

        text.ShouldContain("📅 Günlər doldu: Booking.com, 1-ci mərtəbə\nGiriş: 01.02.2027, Çıxış: 03.02.2027 (2 gecə)");
        text.ShouldContain("🔓 Günlər açıldı: Airbnb, Bütün ev");
        text.ShouldContain("🔁 Tarix dəyişdi: VRBO, 2-ci mərtəbə\nƏvvəl: Giriş: 01.04.2027, Çıxış: 03.04.2027 (2 gecə)\nİndi: Giriş: 01.04.2027, Çıxış: 05.04.2027 (4 gecə)");
        text.ShouldContain("📅 Günlər doldu: Paneldən, 1-ci mərtəbə");
        text.ShouldNotContain("gizli");
    }

    [Fact]
    public async Task Bitmis_qalma_ve_uzaq_bagli_dovr_xeber_deyil()
    {
        AddBlock("block.removed", "2027-01-08..2027-01-10");
        AddBlock("block.removed", "2027-01-08..2027-01-12", unit: UnitId.Floor2);
        AddBlock("block.created", "2027-01-10..2027-01-12", unit: UnitId.Floor2);
        AddBlock("block.created", "2028-02-01..2028-06-28");
        AddBlock("block.removed", "2028-02-01..2028-06-27");

        (await FindBlocksAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task Veziyyetde_qubi_ve_mail_de_gorunur()
    {
        var text = await new ServiceAlerts(_errors, _probe, _clock).DescribeServicesAsync();

        text.ShouldContain("✅ Saytdakı söhbət (Qubi): açıqdır");
        text.ShouldContain("⏸ Əməkdaşlıq təklifinin maillə göndərilməsi: bağlıdır");
        text.ShouldContain("🛑 yeni: cavab vermir");
    }

    [Fact]
    public async Task Oxunmayan_teqvim_bir_defe_bildirilir_duzelende_de()
    {
        var find = new FindAlerts(_source, _clock);
        var state = find.Start();

        _clock.Time = Now.AddMinutes(30);
        (await find.ExecuteAsync(state)).Messages.ShouldBeEmpty();

        _clock.Time = Now.AddMinutes(31);
        var stale = await find.ExecuteAsync(state);
        stale.Messages.ShouldHaveSingleItem().Text.ShouldContain("Booking.com, 1-ci mərtəbə");
        (await find.ExecuteAsync(stale.State)).Messages.ShouldBeEmpty();

        _source.LastSyncedAt = _clock.Time;
        (await find.ExecuteAsync(stale.State)).Messages.ShouldHaveSingleItem().Text.ShouldContain("yenidən oxunur");
    }

    [Fact]
    public async Task Eyni_xeta_saatda_bir_defe_bildirilir()
    {
        var alerts = new ServiceAlerts(_errors, _probe, _clock);
        _errors.Add("3 dövrədir oxunmur");
        _errors.Add("4 dövrədir oxunmur");
        _errors.Add("başqa xəta");

        await alerts.ExecuteAsync(Send);
        _sent.Count.ShouldBe(2);
        _sent[0].ShouldContain("(2 dəfə)");

        _errors.Add("5 dövrədir oxunmur");
        await alerts.ExecuteAsync(Send);
        _sent.Count.ShouldBe(2);
        _errors.Pending.ShouldBeEmpty();

        _clock.Time = Now + ServiceAlerts.RepeatAfter;
        _errors.Add("40 dövrədir oxunmur");
        await alerts.ExecuteAsync(Send);
        _sent.Count.ShouldBe(3);
    }

    [Fact]
    public async Task Gonderilmeyen_xeta_itmir()
    {
        var alerts = new ServiceAlerts(_errors, _probe, _clock);
        _errors.Add("xəta");

        await Should.ThrowAsync<BotMessengerException>(() => alerts.ExecuteAsync(_ => throw new BotMessengerException("şəbəkə")));
        await alerts.ExecuteAsync(Send);

        _sent.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Dayanan_ve_qalxan_xidmet_bildirilir()
    {
        var alerts = new ServiceAlerts(_errors, _probe, _clock);

        _probe.IsUp = false;
        await alerts.ExecuteAsync(Send);
        await alerts.ExecuteAsync(Send);
        _sent.ShouldHaveSingleItem().ShouldContain("dayanıb");

        _probe.IsUp = true;
        await alerts.ExecuteAsync(Send);
        _sent.Count.ShouldBe(2);
    }
}
