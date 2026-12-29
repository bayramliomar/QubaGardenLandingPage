using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Availability;
using QubaGarden.Application.Bookings;
using QubaGarden.Application.Chat;
using QubaGarden.Application.Export;
using QubaGarden.Domain.Bookings;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;
using QubaGarden.Infrastructure;
using QubaGarden.Infrastructure.Persistence;
using QubaGarden.Infrastructure.Persistence.Repositories;
using Shouldly;

namespace QubaGarden.Integration.Tests;

/// <summary>Rezervasiyanın ayrıca test bazası — bir dəfə sıfırdan qurulur.</summary>
public sealed class BookingDatabase : IAsyncLifetime
{
    // Ünvan qəsdən sabitdir: baza silinir, konfiqurasiyadan oxunsaydı real baza silinə bilərdi.
    internal const string ConnectionString =
        "Host=localhost;Port=5432;Database=qubagarden_booking_test;Username=qubagarden;Password=localdev";

    internal const string BotConnectionString = ConnectionString + ";Options=-c role=qubagarden-bot";

    public Task InitializeAsync() => AdminDatabase.CreateAsync(ConnectionString);

    public Task DisposeAsync() => Task.CompletedTask;
}

/// <summary>
/// İstəkdən təsdiqə qədər real Postgres-də: sayt bazanın sahibi, bot isə serverdəki kimi məhdud istifadəçi ilə işləyir.
/// Hər test ayrı günlərdədir. <c>docker compose up -d</c> tələb edir.
/// </summary>
public sealed class BookingDatabaseTests : IClassFixture<BookingDatabase>, IAsyncLifetime
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Time { get; set; } = new(2027, 2, 1, 8, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Time;
    }

    private readonly Clock _clock = new();
    private readonly ServiceProvider _site;
    private readonly ServiceProvider _bot;

    public BookingDatabaseTests()
    {
        _site = Services(BookingDatabase.ConnectionString)
            .AddSingleton(new BookingSettings("0000", new HashSet<DateOnly>()))
            .AddSingleton<BookingLimits>()
            .AddScoped<GetAvailability>()
            .AddScoped<CheckStay>()
            .AddScoped<PriceStay>()
            .AddScoped<MakeBooking>()
            .AddScoped<AskDiscount>()
            .AddScoped<BuildChannelFeed>()
            .AddScoped<ForgetBookings>()
            .BuildServiceProvider();
        _bot = Services(BookingDatabase.BotConnectionString)
            .AddScoped<ManageBookings>()
            .AddScoped<GetBookings>()
            .AddScoped<FindBookingNews>()
            .BuildServiceProvider();

        IServiceCollection Services(string connectionString) =>
            new ServiceCollection().AddInfrastructure(connectionString).AddBookingStore().AddSingleton<TimeProvider>(_clock);
    }

    public Task InitializeAsync() => RefreshCalendarsAsync();

    public async Task DisposeAsync()
    {
        await _site.DisposeAsync();
        await _bot.DisposeAsync();
    }

    /// <summary>Köhnə təqvimlə istək qəbul olunmur, ona görə hamısı indicə oxunmuş sayılır.</summary>
    private async Task RefreshCalendarsAsync()
    {
        await using var context = AdminDatabase.CreateContext(BookingDatabase.ConnectionString);
        foreach (var id in await context.Listings.Select(listing => listing.Id).ToListAsync())
        {
            await new SyncWriter(context).ApplyAsync(new ListingSync(id, [], [], [], _clock.Time), CancellationToken.None);
        }
    }

    private static async Task<T> UseAsync<TService, T>(ServiceProvider services, Func<TService, Task<T>> action)
        where TService : notnull
    {
        await using var scope = services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    private Task<(BookingOutcome Outcome, Booking? Booking)> AskAsync(DateRange days, UnitId unit = UnitId.Floor1, Guid? conversation = null, int? total = null) =>
        UseAsync<MakeBooking, (BookingOutcome, Booking?)>(_site, make => make.ExecuteAsync(
            new BookingWish(conversation, days.Start, days.End, unit, 4, "Aysel", "050 123 45 67", total ?? (unit == UnitId.WholeHouse ? 480 : 240)),
            Guid.NewGuid().ToString()));

    private Task<string?> PressAsync(string command) => UseAsync<ManageBookings, string?>(_bot, manage => manage.ExecuteAsync(command));

    /// <summary>Çərşənbə axşamından iki gecə.</summary>
    private static DateRange Tuesday(int month, int day)
    {
        var start = new DateOnly(2027, month, day);
        start.DayOfWeek.ShouldBe(DayOfWeek.Tuesday);
        return new DateRange(start, start.AddDays(2));
    }

    private static async Task<List<CalendarBlock>> BlocksAsync(DateRange days)
    {
        await using var context = AdminDatabase.CreateContext(BookingDatabase.ConnectionString);
        return await context.Blocks.AsNoTracking().Where(b => b.Range.Start < days.End && b.Range.End > days.Start).ToListAsync();
    }

    [Fact]
    public async Task Eyni_anda_yazan_on_iki_qonaqdan_yalniz_biri_gunleri_goturur()
    {
        // Birinci dəfə bağlantılar yeni açılır və qonaqlar növbə ilə gəlir; əsl yarış sonrakı günlərdədir.
        foreach (var days in new[] { Tuesday(7, 6), Tuesday(7, 13), Tuesday(7, 20), Tuesday(7, 27), Tuesday(8, 3) })
        {
            var answers = await Task.WhenAll(Enumerable.Range(0, 12)
                .Select(i => Task.Run(() => AskAsync(days, i % 2 == 0 ? UnitId.Floor1 : UnitId.WholeHouse))));

            answers.Count(answer => answer.Outcome == BookingOutcome.Made).ShouldBe(1);
            answers.Count(answer => answer.Outcome == BookingOutcome.Taken).ShouldBe(11);
            (await BlocksAsync(days)).ShouldBeEmpty("günləri yalnız sahibkarın təsdiqi bağlayır");
        }
    }

    [Fact]
    public async Task On_bes_deqiqeden_sonra_gunler_acilir_ve_gec_tesdiq_ikinci_qonagi_silmir()
    {
        var days = Tuesday(4, 13);
        var first = (await AskAsync(days)).Booking.ShouldNotBeNull();
        first.Number.ShouldBeGreaterThanOrEqualTo(1001);

        _clock.Time += Booking.HoldTime - TimeSpan.FromSeconds(1);
        (await AskAsync(days)).Outcome.ShouldBe(BookingOutcome.Taken);
        _clock.Time += TimeSpan.FromSeconds(1);
        var second = (await AskAsync(days)).Booking.ShouldNotBeNull();

        (await PressAsync($"/beh_{first.Number}")).ShouldNotBeNull().ShouldContain("təsdiqlənmədi");
        (await PressAsync($"/beh_{second.Number}")).ShouldNotBeNull().ShouldContain("Təsdiqləndi");
        (await BlocksAsync(days)).ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Bitmis_istek_tesdiqlenerken_yazan_qonaqla_birlikde_yalniz_biri_qalir()
    {
        // Yalnız növbə bunu saxlayır: hər ikisi günləri boş görə bilərdi.
        foreach (var days in new[] { Tuesday(6, 1), Tuesday(6, 8), Tuesday(6, 15), Tuesday(6, 22) })
        {
            var late = (await AskAsync(days)).Booking.ShouldNotBeNull();
            _clock.Time += Booking.HoldTime;
            await RefreshCalendarsAsync();

            var confirm = Task.Run(() => PressAsync($"/beh_{late.Number}"));
            var ask = Task.Run(() => AskAsync(days));
            await Task.WhenAll(confirm, ask);

            var isConfirmed = (await confirm).ShouldNotBeNull().StartsWith('✅');
            isConfirmed.ShouldNotBe((await ask).Outcome == BookingOutcome.Made);
            (await BlocksAsync(days)).Count.ShouldBe(isConfirmed ? 1 : 0);
        }
    }

    [Fact]
    public async Task Tesdiq_gunleri_baglayir_platformalara_ve_siyahiya_dusur()
    {
        var days = Tuesday(5, 4);
        var since = _clock.Time - TimeSpan.FromMinutes(1);
        var booking = (await AskAsync(days)).Booking.ShouldNotBeNull();
        _clock.Time += TimeSpan.FromMinutes(1);
        await UseAsync<MakeBooking, Booking?>(_site, make => make.SayPaidAsync(booking.Id));
        _clock.Time += TimeSpan.FromMinutes(1);

        var news = await UseAsync<FindBookingNews, (IReadOnlyList<BotMessage> Messages, DateTimeOffset)>(_bot, find => find.ExecuteAsync(since));
        news.Messages.Count(message => message.Text.Contains($"№{booking.Number} ", StringComparison.Ordinal)).ShouldBe(2);

        // Düymə bir neçə dəfə basılsa da bir blok yaranır.
        var answers = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(() => PressAsync($"/beh_{booking.Number}"))));
        answers.Count(answer => answer!.StartsWith('✅')).ShouldBe(1);

        var block = (await BlocksAsync(days)).ShouldHaveSingleItem();
        (block.Unit, block.Range, block.Source, block.CreatedBy, block.Note)
            .ShouldBe((UnitId.Floor1, days, BlockSource.Manual, "telegram", $"Qubi №{booking.Number}"));
        await using (var context = AdminDatabase.CreateContext(BookingDatabase.ConnectionString))
        {
            var text = $"Manual {days}";
            (await context.AuditLog.CountAsync(a => a.Action == "block.created" && a.Actor == "telegram" && a.Details == text)).ShouldBe(1);
        }

        (await UseAsync<IBookingStore, Booking?>(_site, store => store.FindAsync(booking.Id, CancellationToken.None)))
            .ShouldNotBeNull().StatusAt(_clock.Time).ShouldBe(BookingStatus.Confirmed);
        (await UseAsync<GetBookings, string>(_bot, async bookings => ManageBookings.DescribeList(await bookings.ExecuteAsync()))).ShouldContain($"№{booking.Number} · Aysel, +994501234567");
        (await UseAsync<GetBookings, string>(_bot, async bookings => ManageBookings.DescribeIncome(await bookings.ExecuteAsync()))).ShouldContain("Cəmi: ");

        _clock.Time += TimeSpan.FromMinutes(2);
        foreach (var target in new[] { Channel.Airbnb, Channel.Booking, Channel.Vrbo })
        {
            (await BusyAsync(UnitId.Floor1, target)).ShouldBe([days]);
            (await BusyAsync(UnitId.WholeHouse, target)).ShouldBe([days]);
            (await BusyAsync(UnitId.Floor2, target)).ShouldBeEmpty();
        }

        async Task<IReadOnlyList<DateRange>> BusyAsync(UnitId unit, Channel target) =>
            (await UseAsync<BuildChannelFeed, ChannelFeed>(_site, feed => feed.ExecuteAsync(unit, target, days))).BusyRanges;
    }

    [Fact]
    public async Task Endirime_sahibkar_bir_defe_cavab_verir_ve_qiymet_yalniz_o_sohbetde_deyisir()
    {
        var days = Tuesday(5, 11);
        var conversation = Guid.NewGuid();
        await UseAsync<AskDiscount, string>(_site, ask => ask.ExecuteAsync(conversation, UnitId.Floor1, days, 220));
        var request = (await UseAsync<IDiscountStore, IReadOnlyList<DiscountRequest>>(_site, store => store.GetAsync(conversation, CancellationToken.None)))
            .ShouldHaveSingleItem();

        (await PressAsync($"/he_{request.Number}")).ShouldNotBeNull().ShouldContain("220 AZN");
        (await PressAsync($"/yox_{request.Number}")).ShouldNotBeNull().ShouldContain("artıq verilib");

        (await AskAsync(days, total: 220)).Outcome.ShouldBe(BookingOutcome.PriceChanged);
        (await AskAsync(days, conversation: conversation, total: 220)).Booking.ShouldNotBeNull().Total.ShouldBe(220);
    }

    [Fact]
    public async Task Otuz_gunden_sonra_yalniz_tesdiqlenmemis_istek_silinir()
    {
        var kept = (await AskAsync(Tuesday(5, 18))).Booking.ShouldNotBeNull();
        var forgotten = (await AskAsync(Tuesday(5, 25))).Booking.ShouldNotBeNull();
        await PressAsync($"/beh_{kept.Number}");

        _clock.Time += Booking.UnconfirmedLifetime + TimeSpan.FromMinutes(1);
        await using (var scope = _site.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<ForgetBookings>().ExecuteAsync();
        }

        (await FindAsync(kept.Id)).ShouldNotBeNull();
        (await FindAsync(forgotten.Id)).ShouldBeNull();

        Task<Booking?> FindAsync(Guid id) => UseAsync<IBookingStore, Booking?>(_site, store => store.FindAsync(id, CancellationToken.None));
    }

    [Fact]
    public async Task Bot_rezervasiyani_deyise_bilmir_gun_aca_bilmir_ve_qeydleri_oxumur()
    {
        await using var bot = AdminDatabase.CreateContext(BookingDatabase.BotConnectionString);
        foreach (var forbidden in new[]
        {
            "update bookings set total = 1",
            "update bookings set phone = '+1'",
            "delete from bookings",
            "insert into discount_requests (id) values (gen_random_uuid())",
            "update discount_requests set wanted_total = 1",
            "delete from calendar_blocks",
            "update calendar_blocks set end_date = start_date + 1",
            "select note from calendar_blocks",
            "insert into calendar_blocks (id, unit_id, source, start_date, end_date, created_by, created_at) values (gen_random_uuid(), 1, 1, '2027-07-01', '2027-07-02', 'admin', now())",
            "insert into calendar_blocks (id, unit_id, source, source_channel, external_uid, start_date, end_date, created_by, created_at) values (gen_random_uuid(), 1, 2, 1, 'x', '2027-07-01', '2027-07-02', 'telegram', now())",
        })
        {
            (await Should.ThrowAsync<PostgresException>(() => bot.Database.ExecuteSqlRawAsync(forbidden), forbidden))
                .SqlState.ShouldBe(PostgresErrorCodes.InsufficientPrivilege, forbidden);
        }
    }
}
