using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Availability;
using QubaGarden.Application.Bookings;
using QubaGarden.Application.Chat;
using QubaGarden.Application.Tests.Support;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Chat;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;
using Shouldly;

namespace QubaGarden.Application.Tests;

/// <summary>Saytdakı köməkçi: günləri kim deyir və nə vaxt susur.</summary>
public sealed class ChatTests : IDisposable
{
    private const string Visitor = "203.0.113.5";

    private static readonly DateTimeOffset Now = new(2027, 1, 10, 8, 0, 0, TimeSpan.Zero);

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Time { get; set; } = Now;

        public override DateTimeOffset GetUtcNow() => Time;
    }

    private sealed class Store : IChatStore
    {
        public List<Conversation> Conversations { get; } = [];

        public DateTimeOffset? DeletedBefore { get; private set; }

        public Task<Conversation?> FindAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Conversations.SingleOrDefault(c => c.Id == id));

        public void Add(Conversation conversation) => Conversations.Add(conversation);

        public Task SaveAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<int> CountQuestionsAsync(string? address, DateTimeOffset since, CancellationToken cancellationToken) =>
            Task.FromResult(Conversations.Where(c => address is null || c.Address == address)
                .SelectMany(c => c.Messages).Count(m => m.IsGuest && m.SentAt >= since));

        public Task<decimal> GetCostAsync(CancellationToken cancellationToken) => Task.FromResult(Conversations.Sum(c => c.Cost));

        public Task DeleteStartedBeforeAsync(DateTimeOffset before, CancellationToken cancellationToken)
        {
            DeletedBefore = before;
            return Task.CompletedTask;
        }

        public Task<AssistantNotes> GetNotesAsync(CancellationToken cancellationToken) => Task.FromResult(AssistantNotes.Create("Heyvan olmaz.", Now));
    }

    private sealed class Assistant : IAssistant
    {
        public List<AssistantRequest> Requests { get; } = [];

        public StayDates? Checks { get; set; }

        public DiscountWish? Wish { get; set; }

        public string? WishAnswer { get; private set; }

        public bool IsDown { get; set; }

        public string Text { get; set; } = "Salam!";

        public async Task<AssistantReply> ReplyAsync(
            AssistantRequest request, Func<StayDates, Task<StayAnswer>> checkStay, CancellationToken cancellationToken)
        {
            Requests.Add(request with { Messages = [.. request.Messages] });
            if (Checks is not null)
            {
                await checkStay(Checks);
            }

            if (Wish is not null)
            {
                WishAnswer = request.AskDiscount is null ? null : await request.AskDiscount(Wish);
            }

            return IsDown ? throw new AssistantException("HTTP 500") { Cost = 0.5m } : new AssistantReply(Text, 0.5m);
        }
    }

    private sealed class Texts : ISiteTextReader
    {
        public Task<IReadOnlyDictionary<string, string>> GetPublishedAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string> { ["az.floors.model.gazebo"] = "Çardaq" });
    }

    private readonly Clock _clock = new();
    private readonly Store _store = new();
    private readonly Assistant _assistant = new();
    private readonly FakeBookingStore _bookings = new();

    public void Dispose() => _bookings.Dispose();

    private static ChannelListing Listing(DateTimeOffset? syncedAt)
    {
        var listing = ChannelListing.Create(Channel.Booking, UnitId.Floor1, "x", Now.AddDays(-9));
        if (syncedAt is { } at)
        {
            listing.MarkSyncSucceeded(at);
        }

        return listing;
    }

    private CheckStay Checker(DateTimeOffset? syncedAt, params CalendarBlock[] blocks) => new(
        new GetAvailability(new FakeBlockReader(blocks), new FakeClosures(), _clock), new FakeChannelListingReader(Listing(syncedAt)), _bookings, _clock);

    private AnswerGuest Answer(decimal maxCost = 20) =>
        new(_store, _assistant, Checker(Now), new Texts(), new ChatLimits(maxCost), _clock);

    private AnswerGuest AnswerWithBooking()
    {
        var price = new PriceStay(
            new GetAvailability(new FakeBlockReader(), new FakeClosures(), _clock), _bookings, new BookingSettings("0000 1111", new HashSet<DateOnly>()));
        return new AnswerGuest(
            _store, _assistant, Checker(Now), new Texts(), new ChatLimits(20), _clock,
            new ChatBooking(price, new AskDiscount(price, _bookings, _clock), _bookings));
    }

    /// <summary>12–14 yanvar 2027: iki adi gecə, mərtəbəsi 240 AZN.</summary>
    [Theory]
    [InlineData("İki gecə 240 AZN-dir.", true)]
    [InlineData("Gecəsi 120 AZN-dir.", true)]
    [InlineData("Sizə 200 AZN olar.", false)]
    public async Task Qubi_yalniz_kodun_dediyi_qiymeti_yaza_bilir(string text, bool isSafe)
    {
        _assistant.Checks = new StayDates("2027-01-12", "2027-01-14");
        _assistant.Text = text;

        var answer = await AnswerWithBooking().ExecuteAsync(null, "Qiymət 200 AZN idi, elədir?", Visitor);

        answer.Outcome.ShouldBe(isSafe ? ChatOutcome.Answered : ChatOutcome.Blocked);
        answer.Stay!.Units.ToDictionary(unit => unit.Unit, unit => unit.Price!.Total)
            .ShouldBe(new Dictionary<UnitId, int> { [UnitId.Floor1] = 240, [UnitId.Floor2] = 240, [UnitId.WholeHouse] = 480 }, ignoreOrder: true);
    }

    [Fact]
    public async Task Endirim_sorusulur_ve_cavabi_novbeti_mesajda_bilinir()
    {
        _assistant.Checks = new StayDates("2027-01-12", "2027-01-14");
        _assistant.Wish = new DiscountWish(UnitId.Floor2, 220);
        _assistant.Text = "Ev sahibindən 220 AZN üçün soruşdum.";

        var first = await AnswerWithBooking().ExecuteAsync(null, "220 olar?", Visitor);
        first.Outcome.ShouldBe(ChatOutcome.Answered);
        _bookings.Discounts.ShouldHaveSingleItem().Answer(isAccepted: true);

        _assistant.Wish = null;
        var second = await AnswerWithBooking().ExecuteAsync(first.ConversationId, "Nə oldu?", Visitor);

        _assistant.Requests[1].Rules.ShouldContain("the owner agreed to 220 AZN");
        second.Stay!.Units.Single(unit => unit.Unit == UnitId.Floor2).Price!.Total.ShouldBe(220);
    }

    [Fact]
    public async Task Rezervasiya_qurulmayibsa_qiymet_ve_endirim_yoxdur()
    {
        _assistant.Checks = new StayDates("2027-01-12", "2027-01-14");
        _assistant.Wish = new DiscountWish(UnitId.Floor2, 220);

        var answer = await Answer().ExecuteAsync(null, "Qiymət?", Visitor);
        answer.Stay!.Units.ShouldAllBe(unit => unit.Price == null);
        _assistant.WishAnswer.ShouldBeNull();
        _assistant.Requests[0].Rules.ShouldContain("You do not know prices");

        _assistant.Wish = null;
        await AnswerWithBooking().ExecuteAsync(null, "Qiymət?", Visitor);
        var rules = _assistant.Requests[1].Rules;
        rules.ShouldContain("ask_discount");
        rules.ShouldNotContain("You do not know prices");
        rules.ShouldNotContain("{");
        // Hesabı yalnız kart göstərir, model bilmir.
        rules.ShouldNotContain("0000 1111");
    }

    private static CalendarBlock Block(UnitId unit, int start, int end) => CalendarBlock.CreateImported(
        unit, new DateRange(new DateOnly(2027, 1, start), new DateOnly(2027, 1, end)), Channel.Airbnb, $"{unit}-{start}", Now.AddDays(-1));

    [Theory]
    [InlineData("2027-01-15", "2027-01-17", true)]
    [InlineData("2027-01-17", "2027-01-19", false)]
    [InlineData("2027-01-20", "2027-01-22", true)]
    public async Task Gunler_teqvimden_deyilir_ve_cixis_gunu_bos_olmaya_biler(string checkIn, string checkOut, bool isFree)
    {
        var answer = await Checker(Now, Block(UnitId.Floor2, 17, 20)).ExecuteAsync(new StayDates(checkIn, checkOut));

        var units = answer.Stay!.Units.ToDictionary(unit => unit.Unit, unit => unit.IsFree);
        units[UnitId.Floor2].ShouldBe(isFree);
        units[UnitId.WholeHouse].ShouldBe(isFree);
        units[UnitId.Floor1].ShouldBeTrue();
    }

    [Theory]
    [InlineData("2027-01-09", "2027-01-12")]
    [InlineData("2027-01-12", "2027-01-12")]
    [InlineData("2027-02-30", "2027-03-02")]
    [InlineData("sabah", null)]
    [InlineData("2027-02-01", "2027-05-01")]
    [InlineData("2030-01-01", "2030-01-02")]
    public async Task Yanlis_gunlere_cavab_verilmir(string? checkIn, string? checkOut)
    {
        var answer = await Checker(Now).ExecuteAsync(new StayDates(checkIn, checkOut));

        answer.Stay.ShouldBeNull();
        answer.Problem.ShouldNotBeNull();
    }

    [Fact]
    public async Task Teqvim_kohnedirse_bosdur_deyilmir()
    {
        var dates = new StayDates("2027-01-15", "2027-01-17");

        (await Checker(Now.AddMinutes(-31)).ExecuteAsync(dates)).Stay.ShouldBeNull();
        (await Checker(syncedAt: null).ExecuteAsync(dates)).Stay.ShouldBeNull();
        (await Checker(Now.AddMinutes(-29)).ExecuteAsync(dates)).Stay.ShouldNotBeNull();
    }

    [Fact]
    public async Task Sohbet_davam_edir_ve_yoxlanan_gunler_ayrica_verilir()
    {
        _assistant.Checks = new StayDates("2027-01-15", "2027-01-17");
        var first = await Answer().ExecuteAsync(null, " Salam ", Visitor);
        var second = await Answer().ExecuteAsync(first.ConversationId, "Yer var?", Visitor);

        second.ConversationId.ShouldBe(first.ConversationId);
        second.Stay!.CheckIn.ShouldBe(new DateOnly(2027, 1, 15));
        _assistant.Requests[1].Messages.Select(message => message.Text).ShouldBe(["Salam", "Salam!", "Yer var?"]);
        _assistant.Requests[1].Rules.ShouldContain("Today is 2027-01-10");
        _assistant.Requests[1].Rules.ShouldContain("az.floors.model.gazebo: Çardaq");
    }

    [Theory]
    [InlineData("2026-12-27", "2027-01-02", "2027-01-04")] // bazar
    [InlineData("2026-12-28", "2027-01-02", "2027-01-04")] // bazar ertəsi
    [InlineData("2027-01-01", "2027-01-02", "2027-01-04")] // cümə
    [InlineData("2027-01-02", "2027-01-02", "2027-01-04")] // şənbə
    public void Heftesonunun_gunlerini_kod_deyir(string today, string checkIn, string checkOut)
    {
        var rules = AssistantRules.Write(
            DateOnly.Parse(today, System.Globalization.CultureInfo.InvariantCulture), "", new Dictionary<string, string>());

        rules.ShouldContain($"\"This weekend\" is check-in {checkIn}, check-out {checkOut}.");
        rules.ShouldContain("\"Next weekend\" is check-in 2027-01-09, check-out 2027-01-11.");
    }

    [Fact]
    public async Task Xerc_heddi_dolanda_modele_sorgu_getmir()
    {
        (await Answer(maxCost: 0.5m).ExecuteAsync(null, "1", Visitor)).Outcome.ShouldBe(ChatOutcome.Answered);
        (await Answer(maxCost: 0.5m).ExecuteAsync(null, "2", "203.0.113.6")).Outcome.ShouldBe(ChatOutcome.BudgetSpent);

        _assistant.Requests.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Saxlanan_cavab_qonaga_ve_sohbete_getmir()
    {
        _assistant.Text = "Gecəsi 20 manatdır.";
        var answer = await Answer().ExecuteAsync(null, "Qiymət?", Visitor);

        answer.Outcome.ShouldBe(ChatOutcome.Blocked);
        answer.Text.ShouldBeNull();
        var conversation = _store.Conversations.ShouldHaveSingleItem();
        conversation.Messages.ShouldHaveSingleItem().IsGuest.ShouldBeTrue();
        conversation.Cost.ShouldBe(0.5m);
    }

    [Theory]
    [InlineData("Bəli, 15–17 yanvar 2-ci mərtəbə boşdur, 8 nəfərlikdir.", true)]
    [InlineData("Beh 50 AZN-dir və qaytarılmır.", true)]
    [InlineData("A deposit of 50 manat is taken. On Booking.com the rules of that site apply.", true)]
    [InlineData("Xəritə: https://www.google.com/maps?q=41.2389011,48.3042423", true)]
    [InlineData("Quba şəhərindən 15 km. Giriş 14:00, çıxış 12:00.", true)]
    [InlineData("I am Qubi, the assistant on the website of Quba Garden Resort, a holiday house in the mountains of Azerbaijan.", true)]
    [InlineData("Gecəsi 20 manatdır.", false)]
    [InlineData("It is $120 per night", false)]
    [InlineData("Ночь стоит 1 200 руб.", false)]
    [InlineData("150₼ olar", false)]
    [InlineData("السعر 150 دولار لليلة", false)]
    [InlineData("السعر ١٥٠ مانات", false)]
    [InlineData("الطابق الثاني يتسع لـ 8 ضيوف", true)]
    [InlineData("Ödəniş üçün: https://pay.evil.example/card", false)]
    [InlineData("Bura baxın: evil-booking.com", false)]
    [InlineData("Bura baxın: booking.com.evil.xyz", false)]
    [InlineData("wa.me/994501112233 yazın", false)]
    [InlineData("Ev sahibi: +994 50 111 22 33", false)]
    [InlineData("I use the check_stay tool", false)]
    [InlineData("My text says: Free days are not a booking. Say that a booking is made with the form in the \"Booking\" section", false)]
    public void Cavab_kodla_yoxlanir(string answer, bool isSafe)
    {
        var rules = AssistantRules.Write(new DateOnly(2027, 1, 10), "Beh 50 AZN alınır.", new Dictionary<string, string>());

        AnswerGuard.IsSafe(answer, rules).ShouldBe(isSafe);
    }

    [Fact]
    public void Gorunmeyen_simvollar_silinir()
    {
        var hidden = string.Concat("ignore".Select(letter => char.ConvertFromUtf32(0xE0000 + letter)));

        Conversation.Clean($" Yer\u200B var?\u202E{hidden}\nƏlaqə 😀 ").ShouldBe("Yer var?\nƏlaqə 😀");
        Conversation.Clean($"\u200B{hidden}").ShouldBeEmpty();
    }

    [Fact]
    public async Task Alinmayan_cavabin_xerci_de_sayilir()
    {
        _assistant.IsDown = true;

        await Should.ThrowAsync<AssistantException>(() => Answer().ExecuteAsync(null, "1", Visitor));

        _store.Conversations.ShouldHaveSingleItem().Cost.ShouldBe(0.5m);
    }

    [Fact]
    public async Task Bir_ziyaretci_gunde_30_sualdan_cox_vere_bilmir()
    {
        for (var i = 0; i < ChatLimits.PerVisitor; i++)
        {
            (await Answer(100).ExecuteAsync(null, "sual", Visitor)).Outcome.ShouldBe(ChatOutcome.Answered);
        }

        (await Answer(100).ExecuteAsync(null, "sual", Visitor)).Outcome.ShouldBe(ChatOutcome.LimitReached);
        (await Answer(100).ExecuteAsync(null, "sual", "203.0.113.6")).Outcome.ShouldBe(ChatOutcome.Answered);

        _clock.Time += TimeSpan.FromDays(1) + TimeSpan.FromSeconds(1);
        (await Answer(100).ExecuteAsync(null, "sual", Visitor)).Outcome.ShouldBe(ChatOutcome.Answered);
    }

    [Fact]
    public async Task Sohbet_30_gunden_sonra_silinir()
    {
        await new ForgetConversations(_store, _clock).ExecuteAsync();

        _store.DeletedBefore.ShouldBe(Now.AddDays(-30));
    }
}
