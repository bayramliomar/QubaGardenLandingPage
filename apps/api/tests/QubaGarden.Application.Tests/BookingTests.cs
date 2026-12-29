using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Alerts;
using QubaGarden.Application.Availability;
using QubaGarden.Application.Bookings;
using QubaGarden.Application.Chat;
using QubaGarden.Application.Tests.Support;
using QubaGarden.Domain.Bookings;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;
using Shouldly;

namespace QubaGarden.Application.Tests;

/// <summary>İstəkdən təsdiqə qədər: qiyməti kod deyir, qərarı sahibkar verir.</summary>
public sealed class BookingTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2027, 2, 1, 8, 0, 0, TimeSpan.Zero);

    /// <summary>9–11 fevral 2027, çərşənbə axşamı və çərşənbə gecələri.</summary>
    private static readonly DateRange Days = new(new DateOnly(2027, 2, 9), new DateOnly(2027, 2, 11));

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Time { get; set; } = Now;

        public override DateTimeOffset GetUtcNow() => Time;
    }

    private sealed class Closures : IPlatformClosureReader
    {
        public List<ClosedByPlatform> Items { get; } = [];

        public Task<IReadOnlyList<ClosedByPlatform>> GetAsync(DateRange window, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ClosedByPlatform>>([.. Items.Where(item => item.Range.Overlaps(window))]);
    }

    /// <summary>Bağlanan günlər dərhal oxunur, bazadakı kimi.</summary>
    private sealed class Blocks(List<CalendarBlock> blocks) : IBlockReader
    {
        public Task<IReadOnlyList<CalendarBlock>> GetBlocksAsync(
            IReadOnlyCollection<UnitId> units, DateRange window, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CalendarBlock>>([.. blocks.Where(b => units.Contains(b.Unit) && b.Range.Overlaps(window))]);
    }

    private readonly Clock _clock = new();
    private readonly FakeBookingStore _store = new();
    private readonly Closures _closures = new();
    private readonly Guid _conversation = Guid.NewGuid();
    private readonly MakeBooking _make;
    private readonly ManageBookings _manage;
    private readonly GetBookings _overview;
    private readonly AskDiscount _askDiscount;
    private readonly PriceStay _price;
    private readonly CheckStay _check;
    private readonly FindBookingNews _news;

    public BookingTests()
    {
        var blocks = new Blocks(_store.Blocks);
        var availability = new GetAvailability(blocks, _closures, _clock);
        _check = new CheckStay(availability, new FakeChannelListingReader(), _store, _clock);
        _price = new PriceStay(availability, _store, new BookingSettings("0000", new HashSet<DateOnly>()));
        _make = new MakeBooking(_store, blocks, _check, _price, new BookingLimits(_clock), _clock);
        _manage = new ManageBookings(_store, _store, _closures, _clock);
        _overview = new GetBookings(_store, _clock);
        _askDiscount = new AskDiscount(_price, _store, _clock);
        _news = new FindBookingNews(_store, _store, _clock);
    }

    public void Dispose() => _store.Dispose();

    private Task<(BookingOutcome Outcome, Booking? Booking)> MakeAsync(
        UnitId unit = UnitId.Floor2, int total = 240, string address = "203.0.113.5", DateRange? days = null) =>
        _make.ExecuteAsync(
            new BookingWish(_conversation, (days ?? Days).Start, (days ?? Days).End, unit, 4, "Aysel", "050 123 45 67", total), address);

    private void Block(UnitId unit, DateRange days, DateTimeOffset at) => _store.Blocks.Add(CalendarBlock.CreateManual(unit, days, "admin", at));

    [Fact]
    public async Task Istek_gunleri_saxlayir_vaxt_bitende_acir_ve_teqvime_toxunmur()
    {
        (await MakeAsync()).Outcome.ShouldBe(BookingOutcome.Made);

        (await MakeAsync(address: "203.0.113.6")).Outcome.ShouldBe(BookingOutcome.Taken);
        (await MakeAsync(UnitId.WholeHouse, 480, "203.0.113.6")).Outcome.ShouldBe(BookingOutcome.Taken);
        (await MakeAsync(UnitId.Floor1, 240, "203.0.113.6")).Outcome.ShouldBe(BookingOutcome.Made);
        _store.Blocks.ShouldBeEmpty();

        _clock.Time += Booking.HoldTime;
        (await MakeAsync(address: "203.0.113.7")).Outcome.ShouldBe(BookingOutcome.Made);
    }

    [Fact]
    public async Task Eyni_anda_iki_qonaqdan_yalniz_biri_goturur()
    {
        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => Task.Run(() => MakeAsync(address: $"203.0.113.{i}"))));

        results.Count(result => result.Outcome == BookingOutcome.Made).ShouldBe(1);
    }

    [Fact]
    public async Task Panelde_indice_baglanan_gun_satilmir()
    {
        Block(UnitId.WholeHouse, Days, Now.AddSeconds(-5));

        (await MakeAsync()).Outcome.ShouldBe(BookingOutcome.Taken);
    }

    [Fact]
    public async Task Qiymeti_brauzer_deyise_bilmir_ve_istek_sayi_mehduddur()
    {
        (await MakeAsync(total: 50)).Outcome.ShouldBe(BookingOutcome.PriceChanged);

        for (var i = 0; i < BookingLimits.PerVisitor; i++)
        {
            (await MakeAsync()).Outcome.ShouldBe(BookingOutcome.Made);
            _clock.Time += Booking.HoldTime;
        }

        (await MakeAsync()).Outcome.ShouldBe(BookingOutcome.LimitReached);
    }

    [Theory]
    [InlineData("/beh_1001")]
    [InlineData("/close 1001")]
    public async Task Tesdiq_gunleri_baglayir_ve_gelire_dusur(string command)
    {
        await MakeAsync();

        (await _manage.ExecuteAsync(command)).ShouldNotBeNull().ShouldStartWith("✅");
        (await _manage.ExecuteAsync(command)).ShouldBe("№1001 artıq təsdiqlənib.");

        var block = _store.Blocks.ShouldHaveSingleItem();
        (block.Unit, block.Range, block.CreatedBy).ShouldBe((UnitId.Floor2, Days, "telegram"));
        block.Note!.ShouldNotContain("Aysel");
        _store.Audits.ShouldHaveSingleItem().Action.ShouldBe("block.created");
        (ManageBookings.DescribeList(await _overview.ExecuteAsync())).ShouldContain("Aysel, +994501234567");
        (ManageBookings.DescribeList(await _overview.ExecuteAsync())).ShouldContain("Cəmi 240 AZN, beh 50, qalıq 190");
        (ManageBookings.DescribeIncome(await _overview.ExecuteAsync())).ShouldContain("Bu gün: 240 AZN (1 rezervasiya)");

        _clock.Time += TimeSpan.FromDays(28);
        (ManageBookings.DescribeIncome(await _overview.ExecuteAsync())).ShouldContain("Bu ay: 0 AZN");
        (ManageBookings.DescribeIncome(await _overview.ExecuteAsync())).ShouldContain("Cəmi: 240 AZN");
    }

    [Fact]
    public async Task Cixis_gununden_sonra_rezervasiya_bitmislere_kecir_gelir_qalir()
    {
        await MakeAsync();
        await _manage.ExecuteAsync("/beh_1001");

        _clock.Time = new DateTimeOffset(2027, 2, 11, 12, 0, 0, TimeSpan.Zero);
        (await _overview.ExecuteAsync()).Coming.ShouldHaveSingleItem();

        _clock.Time += TimeSpan.FromDays(1);
        var overview = await _overview.ExecuteAsync();
        overview.Coming.ShouldBeEmpty();
        overview.Past.ShouldHaveSingleItem().Number.ShouldBe(1001);
        (overview.Week, overview.Month, overview.All).ShouldBe((new Income(0, 0), new Income(240, 1), new Income(240, 1)));
    }

    [Fact]
    public async Task Gec_gelen_beh_yalniz_gunler_bosdursa_tesdiqlenir()
    {
        await MakeAsync();
        _clock.Time += TimeSpan.FromHours(1);
        await MakeAsync(address: "203.0.113.6");

        // Günlər indi başqa qonaq üçün saxlanılır.
        (await _manage.ExecuteAsync("/beh_1001")).ShouldNotBeNull().ShouldStartWith("⛔");
        _clock.Time += TimeSpan.FromHours(1);
        (await _manage.ExecuteAsync("/beh_1001")).ShouldNotBeNull().ShouldStartWith("✅");
        (await _manage.ExecuteAsync("/beh_1002")).ShouldNotBeNull().ShouldStartWith("⛔");
    }

    [Fact]
    public async Task Bu_arada_platformada_baglanan_gun_tesdiqlenmir()
    {
        await MakeAsync();
        _closures.Items.Add(new ClosedByPlatform(Channel.Booking, UnitId.Floor2, Days));

        (await _manage.ExecuteAsync("/beh_1001")).ShouldNotBeNull().ShouldStartWith("⛔");
        _store.Blocks.ShouldBeEmpty();
    }

    [Fact]
    public async Task Endirim_yalniz_sahibkarin_hesi_ile_ve_yalniz_bu_sohbetdedir()
    {
        (await _askDiscount.ExecuteAsync(_conversation, UnitId.Floor2, Days, 220)).ShouldContain("has been asked");
        (await _askDiscount.ExecuteAsync(_conversation, UnitId.Floor2, Days, 200)).ShouldContain("already been asked");
        (await _price.ExecuteAsync(Days, _conversation))[UnitId.Floor2].Total.ShouldBe(240);

        (await _manage.ExecuteAsync("/he_1")).ShouldNotBeNull().ShouldContain("220 AZN");

        (await _price.ExecuteAsync(Days, _conversation))[UnitId.Floor2].Total.ShouldBe(220);
        (await _price.ExecuteAsync(Days, Guid.NewGuid()))[UnitId.Floor2].Total.ShouldBe(240);
        (await _price.ExecuteAsync(Days, _conversation))[UnitId.Floor1].Total.ShouldBe(240);
        (await MakeAsync(total: 220)).Booking!.Total.ShouldBe(220);
    }

    [Fact]
    public async Task Redd_edilen_endirim_yeniden_sorusulmur()
    {
        await _askDiscount.ExecuteAsync(_conversation, UnitId.Floor2, Days, 220);
        await _manage.ExecuteAsync("/yox_1");

        (await _askDiscount.ExecuteAsync(_conversation, UnitId.Floor2, Days, 230)).ShouldContain("refused");
        _store.Discounts.Count.ShouldBe(1);
        (await _price.ExecuteAsync(Days, _conversation))[UnitId.Floor2].Total.ShouldBe(240);
    }

    [Theory]
    [InlineData("/beh")]
    [InlineData("/beh_1001 ")]
    [InlineData("/beh_99999999999")]
    [InlineData("salam")]
    public async Task Basqa_yazilar_qerar_sayilmir(string text) => (await _manage.ExecuteAsync(text)).ShouldBeNull();

    [Fact]
    public async Task Her_xeber_bir_defe_deyilir()
    {
        List<(int Minute, BotMessage Message)> told = [];
        DateTimeOffset? until = Now.AddMinutes(-1);
        var id = (await MakeAsync()).Booking!.Id;
        await _askDiscount.ExecuteAsync(_conversation, UnitId.Floor1, Days, 200);

        for (var second = 30; second <= 20 * 60; second += 30)
        {
            _clock.Time = Now.AddSeconds(second);
            if (second == 300)
            {
                await _make.SayPaidAsync(id);
            }

            (var messages, until) = await _news.ExecuteAsync(until);
            told.AddRange(messages.Select(message => (second / 60, message)));
        }

        told.Select(item => (item.Minute, item.Message.Text[..item.Message.Text.IndexOf('\n')])).ShouldBe(
        [
            (0, "🆕 Yeni istək"), (0, "🏷 Endirim istəyi 1"),
            (5, "💰 Qonaq behi göndərdiyini yazır. Hesabınızı yoxlayın."), (15, "⌛ Vaxt bitdi, günlər yenidən boşdur."),
        ], ignoreOrder: true);
        told[0].Message.Text.ShouldContain("12:15");
        told.ShouldAllBe(item => !item.Message.Text.Contains('/'));
        told.SelectMany(item => item.Message.Buttons).OfType<ActionButton>().Select(button => button.Command).Distinct()
            .ShouldBe(["/beh_1001", "/he_1", "/yox_1"], ignoreOrder: true);
        (await _news.ExecuteAsync(toldUntil: null)).Messages.ShouldBeEmpty();
    }

    [Fact]
    public async Task Tesdiqden_sonra_platformalari_yenilemek_xatirladilir()
    {
        await MakeAsync();
        await _manage.ExecuteAsync("/beh_1001");
        var page = new RefreshPage(Channel.Airbnb, [UnitId.Floor2], new Uri("https://misal.az"));
        _clock.Time += TimeSpan.FromSeconds(90);

        var (reminder, _) = await new RemindRefresh(new Events(_store), [page], _clock).ExecuteAsync(Now.AddSeconds(-30));

        reminder.ShouldNotBeNull().Buttons.ShouldHaveSingleItem().Address.ShouldBe(page.Address);
    }

    private sealed class Events(FakeBookingStore store) : IAlertSource
    {
        public Task<IReadOnlyList<Domain.Audit.AuditEntry>> GetEventsAsync(
            IReadOnlyCollection<string> actions, DateTimeOffset after, DateTimeOffset until, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Domain.Audit.AuditEntry>>([.. store.Audits.Where(e => e.OccurredAt > after && e.OccurredAt <= until)]);

        public Task<IReadOnlyList<FeedStatus>> GetFeedsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<FeedStatus>>([]);
    }

    [Fact]
    public async Task Tesdiqlenmemis_istek_30_gunden_sonra_silinir()
    {
        await new ForgetBookings(_store, _clock).ExecuteAsync();

        _store.DeletedBefore.ShouldBe(Now.AddDays(-30));
    }
}
