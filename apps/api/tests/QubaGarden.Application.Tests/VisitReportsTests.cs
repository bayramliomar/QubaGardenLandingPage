using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Visits;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Visits;
using Shouldly;

namespace QubaGarden.Application.Tests;

/// <summary>Botun statistika özətləri.</summary>
public sealed class VisitReportsTests
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Time { get; set; }

        public override DateTimeOffset GetUtcNow() => Time;
    }

    /// <summary>Hər gün eyni sayda nəfər; <see cref="Since"/>-dən əvvəl heç kim.</summary>
    private sealed class Reader : IVisitReader
    {
        public DateOnly? Since { get; set; } = new DateOnly(2020, 1, 1);

        public Func<DateOnly, int> PeopleOn { get; set; } = _ => 10;

        public Task<DateOnly?> GetFirstDayAsync(CancellationToken cancellationToken) => Task.FromResult(Since);

        public Task<VisitTotals> GetTotalsAsync(DateRange days, CancellationToken cancellationToken)
        {
            var people = Enumerable.Range(0, days.Nights).Select(i => days.Start.AddDays(i)).Where(d => d >= Since).Sum(PeopleOn);
            return Task.FromResult(new VisitTotals(people, people * 2, 95));
        }

        public Task<IReadOnlyList<VisitDay>> GetDaysAsync(DateRange days, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<VisitCount>> GetCountriesAsync(DateRange days, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<VisitCount>>([new("AZ", 6), new("TR", 3), new(null, 1)]);

        public Task<IReadOnlyList<VisitCount>> GetActionsAsync(DateRange days, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<VisitCount>>([new(VisitActions.WhatsApp, 4)]);

        public Task<IReadOnlyList<StoredVisit>> GetVisitsAsync(DateRange days, string? country, int count, CancellationToken cancellationToken) =>
            throw new NotSupportedException("Bot internet ünvanlarını oxumamalıdır.");

        public List<StoredJourney> Journeys { get; } = [];

        public Task<IReadOnlyList<StoredJourney>> GetJourneysAsync(DateRange days, int count, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<StoredJourney>>([.. Journeys.Take(count)]);
    }

    private sealed class Chats : IChatTotals
    {
        public DateTimeOffset Today { get; set; }

        public Task<int> CountAsync(DateTimeOffset since, CancellationToken cancellationToken) => Task.FromResult(since == Today ? 3 : 28);

        public Task<decimal> GetCostAsync(CancellationToken cancellationToken) => Task.FromResult(1.234m);
    }

    private readonly Clock _clock = new();
    private readonly Reader _reader = new();

    private readonly Chats _chats = new();

    private VisitReports Create() => new(new GetVisitStats(_reader, _clock), _reader, _chats, _clock);

    /// <summary>Bakı vaxtı.</summary>
    private void SetTime(int year, int month, int day, int hour) =>
        _clock.Time = new DateTimeOffset(year, month, day, hour, 0, 0, TimeSpan.FromHours(4));

    [Fact]
    public async Task Vaxtin_neye_getdiyi_ve_qubinin_xerci_yazilir()
    {
        SetTime(2026, 12, 28, 12);
        _chats.Today = new DateTimeOffset(2026, 12, 28, 0, 0, 0, TimeSpan.FromHours(4));
        _reader.Journeys.Add(new StoredJourney(_clock.Time, "AZ", 75, [], ["3 floors", "6 video:floor1"]));
        _reader.Journeys.Add(new StoredJourney(_clock.Time, "AZ", 25, [], ["1 hero"]));

        var text = await Create().DescribeNowAsync();

        text.ShouldContain("Vaxt nəyə gedib:\n• Videoya baxmaq: 1 dəq 9 san (69%)\n• Ana səhifə: 25 san (25%)\n• Evimiz bölməsi: 6 san (6%)");
        text.ShouldContain("• Bu gün: 3\n• Son 30 gün: 28, xərc 1.23 $");
    }

    [Fact]
    public async Task Son_girisler_addimlari_ile_ve_telegramin_heddinde_gorunur()
    {
        SetTime(2026, 12, 28, 12);
        (await Create().DescribeLatestAsync()).ShouldContain("giriş olmayıb");

        _reader.Journeys.Add(new StoredJourney(_clock.Time, "AZ", 75, [], ["3 floors", "6 video:floor1"]));
        _reader.Journeys.Add(new StoredJourney(_clock.Time, null, 20, ["whatsapp"], []));
        for (var i = 0; i < 5; i++)
        {
            _reader.Journeys.Add(new StoredJourney(_clock.Time, "AZ", 7200, [],
                [.. Enumerable.Range(0, 60).Select(second => $"{second} {(second % 2 == 0 ? "photos:floor1" : "roomPhotos:floor2")}")]));
        }

        var text = await Create().DescribeLatestAsync();

        text.ShouldContain("Azərbaycan, 28.12.2026 12:00\nSaytda qalıb: 1 dəq 15 san\n• Evimiz bölməsi: 6 san\n• Videoya baxmaq, 1-ci mərtəbə: 1 dəq 9 san");
        text.ShouldContain("Basıb: WhatsApp");
        text.ShouldContain("Daha 48 addım: 119 dəq 48 san");
        text.Length.ShouldBeLessThan(4096);
    }

    [Fact]
    public async Task Heftelik_ozet_bazar_ertesi_seher_bir_defe_gelir()
    {
        var monday = new DateOnly(2027, 1, 11);
        _reader.PeopleOn = day => day >= monday.AddDays(-7) ? 12 : 10;

        SetTime(2027, 1, 11, 8);
        var (early, waiting) = await Create().FindDueAsync(monday.AddDays(-1));
        early.ShouldBeEmpty();
        waiting.ShouldBe(monday.AddDays(-1));

        SetTime(2027, 1, 11, 9);
        var (messages, until) = await Create().FindDueAsync(waiting);
        var text = messages.ShouldHaveSingleItem();
        text.ShouldContain("Həftəlik özət: 04.01 – 10.01.2027");
        text.ShouldContain("84 nəfər (↑ 20%)");
        text.ShouldContain("1 dəq 35 san");
        text.ShouldContain("Türkiyə: 3 nəfər");
        text.ShouldContain("Məlum deyil: 1 nəfər");
        text.ShouldContain("WhatsApp: 4 dəfə");

        (await Create().FindDueAsync(until)).Messages.ShouldBeEmpty();
    }

    [Fact]
    public async Task Yanvarin_birinde_ayliq_ve_illik_gelir()
    {
        SetTime(2027, 1, 1, 10);

        var (messages, _) = await Create().FindDueAsync(new DateOnly(2026, 12, 31));

        messages.Count.ShouldBe(2);
        messages[0].ShouldContain("Aylıq özət: dekabr 2026");
        messages[0].ShouldContain("310 nəfər (↑ 3%)");
        messages[1].ShouldContain("İllik özət: 2026");
    }

    [Fact]
    public async Task Adi_gunde_ve_ilk_ise_dusmede_mesaj_yoxdur()
    {
        SetTime(2027, 1, 11, 10);
        (await Create().FindDueAsync(reportedUntil: null)).ShouldSatisfyAllConditions(
            due => due.Messages.ShouldBeEmpty(),
            due => due.ReportedUntil.ShouldBe(new DateOnly(2027, 1, 11)));

        SetTime(2027, 1, 13, 10);
        (await Create().FindDueAsync(new DateOnly(2027, 1, 12))).Messages.ShouldBeEmpty();
    }

    [Fact]
    public async Task Yarimciq_dovr_muqayise_edilmir_sayilmamis_dovr_gonderilmir()
    {
        SetTime(2027, 1, 11, 10);
        var sunday = new DateOnly(2027, 1, 10);

        _reader.Since = new DateOnly(2027, 1, 8);
        var text = (await Create().FindDueAsync(sunday)).Messages.ShouldHaveSingleItem();
        text.ShouldContain("30 nəfər\n");
        text.ShouldContain("Sayılma 08.01.2027 tarixindən başlayıb.");

        _reader.Since = new DateOnly(2027, 1, 11);
        (await Create().FindDueAsync(sunday)).Messages.ShouldBeEmpty();
        _reader.Since = null;
        (await Create().FindDueAsync(sunday)).Messages.ShouldBeEmpty();
    }

    [Fact]
    public async Task Sorusanda_dord_dovr_birden_verilir()
    {
        SetTime(2027, 1, 13, 10);

        var text = await Create().DescribeNowAsync();

        text.ShouldContain("Bu gün: 10 nəfər (dünən: 10)");
        text.ShouldContain("Son 7 gün: 70 nəfər (dəyişməyib)");
        text.ShouldContain("Son 30 gün: 300 nəfər");
        text.ShouldContain("Son 1 il: 3650 nəfər");
    }
}
