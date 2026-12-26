using Microsoft.EntityFrameworkCore;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;
using QubaGarden.Infrastructure.Persistence;
using QubaGarden.Infrastructure.Persistence.Repositories;
using Shouldly;

namespace QubaGarden.Integration.Tests.Persistence;

/// <summary>
/// Real Postgres-də ayrıca <c>qubagarden_test</c> bazası. Hər işə salmada sıfırdan qurulur.
/// </summary>
/// <remarks>
/// <c>docker compose up -d</c> tələb edir. Ünvan qəsdən sabitdir: baza silindiyinə görə
/// konfiqurasiyadan oxunsaydı, səhv ayar real bazanı silə bilərdi.
/// </remarks>
public sealed class TestDatabase : IAsyncLifetime
{
    private const string ConnectionString =
        "Host=localhost;Port=5432;Database=qubagarden_test;Username=qubagarden;Password=localdev";

    internal static QubaGardenDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<QubaGardenDbContext>()
            .UseNpgsql(ConnectionString, npgsql => npgsql.MigrationsHistoryTable("__migrations"))
            .Options);

    public async Task InitializeAsync()
    {
        await using var context = CreateContext();
        await context.Database.EnsureDeletedAsync();
        await context.Database.MigrateAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public sealed class RepositoryTests(TestDatabase database) : IClassFixture<TestDatabase>
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly TestDatabase _database = database;

    private static DateRange January => new(new DateOnly(2027, 1, 1), new DateOnly(2027, 2, 1));

    [Fact]
    public async Task Migrationdan_sonra_alti_elan_aktivdir()
    {
        _database.ShouldNotBeNull();
        await using var context = TestDatabase.CreateContext();

        var listings = await new ChannelListingRepository(context).GetActiveAsync(CancellationToken.None);

        listings.Select(l => (l.Channel, l.Unit)).ShouldBe(
            [
                (Channel.Airbnb, UnitId.Floor1),
                (Channel.Airbnb, UnitId.Floor2),
                (Channel.Airbnb, UnitId.WholeHouse),
                (Channel.Booking, UnitId.Floor1),
                (Channel.Booking, UnitId.Floor2),
                (Channel.Vrbo, UnitId.Floor1),
            ],
            ignoreOrder: true);
    }

    [Fact]
    public async Task Yalniz_pencereye_dusen_bloklar_oxunur()
    {
        await using var context = TestDatabase.CreateContext();
        // Tranzaksiya geri qaytarılır — digər testlər bu blokları görmür.
        await using var transaction = await context.Database.BeginTransactionAsync();

        context.Blocks.AddRange(
            Block(UnitId.Floor1, "2026-12-28", "2027-01-03", "bashlangici-kesir"),
            Block(UnitId.Floor1, "2027-01-31", "2027-02-05", "sonu-kesir"),
            Block(UnitId.Floor1, "2026-12-28", "2027-01-01", "evvelce-bitir"),
            Block(UnitId.Floor1, "2027-02-01", "2027-02-03", "sonra-bashlayir"),
            Block(UnitId.Floor2, "2027-01-10", "2027-01-12", "bashqa-bolme"));
        await context.SaveChangesAsync();

        var blocks = await new BlockRepository(context)
            .GetBlocksAsync([UnitId.Floor1], January, CancellationToken.None);

        blocks.Select(block => block.ExternalUid).ShouldBe(["bashlangici-kesir", "sonu-kesir"]);
    }

    // ── Yazı ──────────────────────────────────────────────────────────────

    private static Task<ChannelListing> ListingAsync(QubaGardenDbContext context, Channel channel, UnitId unit) =>
        context.Listings.AsNoTracking().SingleAsync(l => l.Channel == channel && l.Unit == unit);

    [Fact]
    public async Task Yazi_bloku_jurnali_ve_vaxti_birlikde_saxlayir()
    {
        await using var context = TestDatabase.CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync();
        var listing = await ListingAsync(context, Channel.Airbnb, UnitId.Floor1);
        var block = Block(UnitId.Floor1, "2027-01-10", "2027-01-12", "yazi");
        var audit = AuditEntry.Record("block.created", "Airbnb", "test", Now, UnitId.Floor1);

        await new SyncWriter(context).ApplyAsync(
            new ListingSync(listing.Id, [block], [], [audit], Now), CancellationToken.None);

        (await context.Blocks.CountAsync(b => b.Id == block.Id)).ShouldBe(1);
        (await context.AuditLog.CountAsync(a => a.Id == audit.Id)).ShouldBe(1);
        (await ListingAsync(context, Channel.Airbnb, UnitId.Floor1)).LastSyncedAt.ShouldBe(Now);
    }

    [Fact]
    public async Task Platformada_bagli_gunler_evez_olunur_ve_blok_sayilmir()
    {
        await using var context = TestDatabase.CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync();
        var listing = await ListingAsync(context, Channel.Vrbo, UnitId.Floor1);
        var writer = new SyncWriter(context);
        DateRange stays = new(new DateOnly(2027, 1, 10), new DateOnly(2027, 1, 12)), goes = new(new DateOnly(2027, 1, 20), new DateOnly(2027, 1, 21));

        await writer.ApplyAsync(new ListingSync(listing.Id, [], [], [], Now) { Closures = [stays, goes] }, CancellationToken.None);
        await writer.RecordFailureAsync(listing.Id, "HTTP 500", CancellationToken.None);
        (await new PlatformClosureReader(context).GetAsync(January, CancellationToken.None)).Count.ShouldBe(2);

        await writer.ApplyAsync(new ListingSync(listing.Id, [], [], [], Now) { Closures = [stays] }, CancellationToken.None);

        (await new PlatformClosureReader(context).GetAsync(January, CancellationToken.None))
            .ShouldBe([new ClosedByPlatform(Channel.Vrbo, UnitId.Floor1, stays)]);
        (await new BlockRepository(context).GetBlocksAsync([UnitId.Floor1], January, CancellationToken.None)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Tarixi_deyisen_rezervasiya_eyni_yazida_evez_olunur()
    {
        // Unikal indeks (kanal, bölmə, UID): köhnə sətir yenisindən əvvəl silinməlidir.
        await using var context = TestDatabase.CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync();
        var listing = await ListingAsync(context, Channel.Airbnb, UnitId.Floor1);
        var writer = new SyncWriter(context);
        var old = Block(UnitId.Floor1, "2027-01-10", "2027-01-12", "eyni-uid");
        var updated = Block(UnitId.Floor1, "2027-01-10", "2027-01-14", "eyni-uid");

        await writer.ApplyAsync(new ListingSync(listing.Id, [old], [], [], Now), CancellationToken.None);
        await writer.ApplyAsync(new ListingSync(listing.Id, [updated], [old], [], Now), CancellationToken.None);

        var stored = await new BlockRepository(context).GetBlocksAsync([UnitId.Floor1], January, CancellationToken.None);
        stored.ShouldHaveSingleItem().Range.ShouldBe(updated.Range);
    }

    [Fact]
    public async Task Eyni_uid_iki_bolmede_ola_biler()
    {
        // Airbnb eyni UID-i həm mərtəbənin, həm bütün evin feed-ində göstərir.
        await using var context = TestDatabase.CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync();

        context.Blocks.AddRange(
            Block(UnitId.Floor1, "2027-01-10", "2027-01-12", "ortaq"),
            Block(UnitId.WholeHouse, "2027-01-10", "2027-01-12", "ortaq"));

        await Should.NotThrowAsync(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task El_ile_qoyulmus_blok_silinmir()
    {
        await using var context = TestDatabase.CreateContext();
        var listing = await ListingAsync(context, Channel.Airbnb, UnitId.Floor1);
        var manual = CalendarBlock.CreateManual(UnitId.Floor1, January, "admin", Now);

        await Should.ThrowAsync<InvalidOperationException>(() => new SyncWriter(context).ApplyAsync(
            new ListingSync(listing.Id, [], [manual], [], Now), CancellationToken.None));
    }

    [Fact]
    public async Task Ugursuz_cekilis_yalniz_xetani_yazir()
    {
        await using var context = TestDatabase.CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync();
        var listing = await ListingAsync(context, Channel.Vrbo, UnitId.Floor1);

        await new SyncWriter(context).RecordFailureAsync(listing.Id, new string('x', 5000), CancellationToken.None);

        var stored = await ListingAsync(context, Channel.Vrbo, UnitId.Floor1);
        stored.ConsecutiveFailures.ShouldBe(1);
        stored.LastError.ShouldNotBeNull().Length.ShouldBe(2000);
        stored.LastSyncedAt.ShouldBeNull();
    }

    // ── İxrac tokeni ──────────────────────────────────────────────────────

    [Fact]
    public async Task Token_elani_tapir_ve_bazada_aciq_metni_qalmir()
    {
        await using var context = TestDatabase.CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync();
        var tokens = new ExportTokenWriter(context, TimeProvider.System);

        var token = await tokens.IssueAsync(Channel.Booking, UnitId.Floor1, CancellationToken.None);

        var listings = new ChannelListingRepository(context);
        var found = (await listings.FindByExportTokenAsync(token, CancellationToken.None)).ShouldNotBeNull();
        (found.Channel, found.Unit).ShouldBe((Channel.Booking, UnitId.Floor1));
        found.ExportTokenHash.ShouldNotBe(token);
        token.Length.ShouldBeGreaterThanOrEqualTo(43, "32 bayt base64url");
        (await listings.FindByExportTokenAsync(token + "x", CancellationToken.None)).ShouldBeNull();
        (await listings.FindByExportTokenAsync(found.ExportTokenHash!, CancellationToken.None)).ShouldBeNull();
    }

    [Fact]
    public async Task Movcud_token_evez_olunmur()
    {
        await using var context = TestDatabase.CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync();
        var tokens = new ExportTokenWriter(context, TimeProvider.System);
        await tokens.IssueAsync(Channel.Booking, UnitId.Floor2, CancellationToken.None);

        await Should.ThrowAsync<DomainException>(
            () => tokens.IssueAsync(Channel.Booking, UnitId.Floor2, CancellationToken.None));
    }

    private static CalendarBlock Block(UnitId unit, string start, string end, string uid) =>
        CalendarBlock.CreateImported(
            unit,
            new DateRange(
                DateOnly.Parse(start, System.Globalization.CultureInfo.InvariantCulture),
                DateOnly.Parse(end, System.Globalization.CultureInfo.InvariantCulture)),
            Channel.Airbnb,
            uid,
            Now);
}
