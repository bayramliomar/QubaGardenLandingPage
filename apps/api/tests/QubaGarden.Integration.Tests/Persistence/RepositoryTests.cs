using Microsoft.EntityFrameworkCore;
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
