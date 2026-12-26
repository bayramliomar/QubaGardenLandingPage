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

/// <summary>
/// Oxuyur və hesablayır, <b>heç nə yazmır</b> — yazı <see cref="ApplyImport"/>-dadır.
/// </summary>
public sealed class ImportChannelFeedTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly DateRange January =
        new(new DateOnly(2027, 1, 1), new DateOnly(2027, 2, 1));

    private static DateRange R(int start, int end) =>
        new(new DateOnly(2027, 1, start), new DateOnly(2027, 1, end));

    private static readonly ChannelListing AirbnbFloor1 =
        ChannelListing.Create(Channel.Airbnb, UnitId.Floor1, "listing-1", Now);

    private static CalendarBlock Imported(string uid, DateRange range) =>
        CalendarBlock.CreateImported(UnitId.Floor1, range, Channel.Airbnb, uid, Now);

    private sealed class StubFeedClient(string? ics = null, Exception? failure = null) : ICalendarFeedClient
    {
        public int Calls { get; private set; }

        public Task<string> FetchAsync(ChannelListing listing, CancellationToken cancellationToken)
        {
            Calls++;
            return failure is not null
                ? Task.FromException<string>(failure)
                : Task.FromResult(ics ?? string.Empty);
        }
    }

    private sealed class StubParser(params ImportedEvent[] events) : IIcsParser
    {
        private readonly ImportedEvent[] _events = events;

        public Exception? Failure { get; init; }

        public IReadOnlyList<ImportedEvent> Parse(string ics) =>
            Failure is not null ? throw Failure : _events;

        public IReadOnlyList<DateRange> Closures { get; init; } = [];

        public IReadOnlyList<DateRange> ParseClosures(string ics) => Closures;
    }

    private static ImportChannelFeed UseCase(
        ICalendarFeedClient client,
        IIcsParser parser,
        params CalendarBlock[] existing) =>
        new(new FakeBlockReader(existing), client, parser);

    // ── Uğurlu yol ────────────────────────────────────────────────────────

    [Fact]
    public async Task Rezervasiyasi_bilinmeyen_bagli_gun_blok_olmur_ayrica_verilir()
    {
        var parser = new StubParser { Closures = [R(10, 12), new DateRange(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 2))] };

        var outcome = await UseCase(new StubFeedClient("ics"), parser).ExecuteAsync(AirbnbFloor1, January);

        outcome.Plan!.ToAdd.ShouldBeEmpty();
        outcome.Closures.ShouldBe([R(10, 12)]);
    }

    [Fact]
    public async Task Feeddeki_yeni_hadise_plana_dusur()
    {
        var useCase = UseCase(new StubFeedClient("ics"), new StubParser(new ImportedEvent("uid-1", R(10, 12))));

        var outcome = await useCase.ExecuteAsync(AirbnbFloor1, January);

        outcome.Succeeded.ShouldBeTrue();
        outcome.EventsRead.ShouldBe(1);
        outcome.Plan.ShouldNotBeNull();
        outcome.Plan.ToAdd.ShouldHaveSingleItem();
        outcome.Plan.Unit.ShouldBe(UnitId.Floor1);
        outcome.Plan.Channel.ShouldBe(Channel.Airbnb);
    }

    [Fact]
    public async Task Deyisiklik_yoxdursa_plan_bosdur()
    {
        var useCase = UseCase(
            new StubFeedClient("ics"),
            new StubParser(new ImportedEvent("uid-1", R(10, 12))),
            Imported("uid-1", R(10, 12)));

        var outcome = await useCase.ExecuteAsync(AirbnbFloor1, January);

        outcome.Plan.ShouldNotBeNull();
        outcome.Plan.HasChanges.ShouldBeFalse();
    }

    [Fact]
    public async Task Legv_olunmus_rezervasiya_silinmeye_duser()
    {
        var useCase = UseCase(new StubFeedClient("ics"), new StubParser(), Imported("uid-1", R(10, 12)));

        var outcome = await useCase.ExecuteAsync(AirbnbFloor1, January);

        outcome.Succeeded.ShouldBeTrue();
        outcome.Plan.ShouldNotBeNull();
        outcome.Plan.ToRemove.ShouldHaveSingleItem();
    }

    // ── Uğursuz çəkiliş heç nə silmir ─────────────────────────────────────

    [Fact]
    public async Task Sebeke_xetasinda_plan_qurulmur()
    {
        // Ən vacib test: xəta anında bazada blok var. Plan qurulsaydı,
        // feed boş göründüyü üçün o blok silinməyə düşərdi və dolu gün açılardı.
        var useCase = UseCase(
            new StubFeedClient(failure: new HttpRequestException("timeout")),
            new StubParser(),
            Imported("uid-1", R(10, 12)));

        var outcome = await useCase.ExecuteAsync(AirbnbFloor1, January);

        outcome.Succeeded.ShouldBeFalse();
        outcome.Plan.ShouldBeNull("uğursuz çəkiliş silmə üçün əsas vermir");
        outcome.Error.ShouldBe("timeout");
    }

    [Fact]
    public async Task Pozuq_feed_parse_xetasi_kimi_qeyd_olunur()
    {
        var useCase = UseCase(
            new StubFeedClient("pozuq"),
            new StubParser { Failure = new FormatException("VEVENT oxunmadı") },
            Imported("uid-1", R(10, 12)));

        var outcome = await useCase.ExecuteAsync(AirbnbFloor1, January);

        outcome.Succeeded.ShouldBeFalse();
        outcome.Plan.ShouldBeNull();
    }

    [Fact]
    public async Task Legv_tokeni_xeta_kimi_yazilmir()
    {
        var useCase = UseCase(
            new StubFeedClient(failure: new OperationCanceledException()),
            new StubParser());

        await Should.ThrowAsync<OperationCanceledException>(
            () => useCase.ExecuteAsync(AirbnbFloor1, January));
    }

    // ── Boş feed ──────────────────────────────────────────────────────────

    [Fact]
    public async Task Hequqi_bos_feed_silmeye_esas_verir()
    {
        // Uğurla çəkilmiş boş feed həqiqətən "heç nə tutulmayıb" deməkdir —
        // xətadan fərqli olaraq buna etibar edilir.
        var useCase = UseCase(new StubFeedClient(""), new StubParser(), Imported("uid-1", R(10, 12)));

        var outcome = await useCase.ExecuteAsync(AirbnbFloor1, January);

        outcome.Succeeded.ShouldBeTrue();
        outcome.Plan.ShouldNotBeNull();
        outcome.Plan.ToRemove.ShouldHaveSingleItem();
    }

    // ── Pəncərə ───────────────────────────────────────────────────────────

    [Fact]
    public async Task Pencereden_kenar_hadise_elave_edilmir()
    {
        // Mart hadisəsi yanvar pəncərəsində "yeni" sayılsaydı, hər çəkilişdə
        // təkrar əlavə edilərdi — bazadan oxunmadığına görə heç vaxt tanınmazdı.
        var march = new DateRange(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5));
        var useCase = UseCase(new StubFeedClient("ics"), new StubParser(new ImportedEvent("uid-mart", march)));

        var outcome = await useCase.ExecuteAsync(AirbnbFloor1, January);

        outcome.EventsRead.ShouldBe(1, "feed-dən oxunan sayı olduğu kimi bildirilir");
        outcome.Plan.ShouldNotBeNull();
        outcome.Plan.ToAdd.ShouldBeEmpty("pəncərədən kənar hadisə plana düşmür");
    }

    // ── Quruluş zəmanəti ──────────────────────────────────────────────────

    [Fact]
    public void Asililiqlar_olmadan_qurulmur()
    {
        var client = new StubFeedClient();
        var parser = new StubParser();

        Should.Throw<ArgumentNullException>(() => new ImportChannelFeed(null!, client, parser));
        Should.Throw<ArgumentNullException>(() => new ImportChannelFeed(new FakeBlockReader(), null!, parser));
        Should.Throw<ArgumentNullException>(() => new ImportChannelFeed(new FakeBlockReader(), client, null!));
    }

    [Fact]
    public void Use_case_yazici_asililigi_qebul_etmir()
    {
        // Hesablama yazıdan ayrıdır: plan qurulan yerdə yazmaq mümkün deyil.
        typeof(ImportChannelFeed)
            .GetConstructors()
            .SelectMany(constructor => constructor.GetParameters())
            .Select(parameter => parameter.ParameterType.Name)
            .ShouldBe(["IBlockReader", "ICalendarFeedClient", "IIcsParser"], ignoreOrder: true);
    }
}
