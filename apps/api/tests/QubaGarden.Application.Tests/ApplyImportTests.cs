using QubaGarden.Application.Import;
using QubaGarden.Application.Tests.Support;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;
using Shouldly;
using Xunit;

namespace QubaGarden.Application.Tests;

/// <summary>Plan bazaya yazılır, amma dolu gün tələsik açılmır.</summary>
public sealed class ApplyImportTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 5, 12, 0, 0, TimeSpan.Zero);

    private static readonly ChannelListing Listing =
        ChannelListing.Create(Channel.Airbnb, UnitId.Floor1, "a", Now);

    private readonly FakeSyncWriter _writer = new();
    private readonly ApplyImport _useCase;

    public ApplyImportTests() => _useCase = new ApplyImport(_writer, new RemovalGuard(), new FixedTime());

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static DateRange R(int start, int end) =>
        new(new DateOnly(2027, 1, start), new DateOnly(2027, 1, end));

    private static CalendarBlock Block(string uid, DateRange range) =>
        CalendarBlock.CreateImported(UnitId.Floor1, range, Channel.Airbnb, uid, Now);

    private Task<ImportOutcome> Run(IEnumerable<CalendarBlock> existing, params ImportedEvent[] feed) =>
        _useCase.ExecuteAsync(
            Listing,
            ImportOutcome.Success(
                Listing,
                BlockReconciler.Plan(UnitId.Floor1, Channel.Airbnb, existing, feed),
                feed.Length));

    [Fact]
    public async Task Yeni_rezervasiya_menbeyi_ile_yazilir()
    {
        var outcome = await Run([], new ImportedEvent("u1", R(10, 12)));

        outcome.Added.ShouldBe(1);
        var sync = _writer.Applied.ShouldHaveSingleItem();
        sync.ListingId.ShouldBe(Listing.Id);
        sync.ToAdd.ShouldHaveSingleItem().OriginatesFrom(Channel.Airbnb).ShouldBeTrue();
        var audit = sync.Audit.ShouldHaveSingleItem();
        audit.Action.ShouldBe("block.created");
        audit.Details.ShouldBe("2027-01-10..2027-01-12");
    }

    [Fact]
    public async Task Legv_yalniz_ucuncu_ardicil_oxunusda_silinir()
    {
        var block = Block("u1", R(10, 12));

        (await Run([block])).PendingRemovals.ShouldBe(1);
        (await Run([block])).Removed.ShouldBe(0);
        (await Run([block])).Removed.ShouldBe(1);

        _writer.Applied[^1].Audit.ShouldHaveSingleItem().Action.ShouldBe("block.removed");
    }

    [Fact]
    public async Task Rezervasiya_qayidanda_sayma_yeniden_baslayir()
    {
        var block = Block("u1", R(10, 12));

        await Run([block]);
        await Run([block]);
        await Run([block], new ImportedEvent("u1", R(10, 12)));

        (await Run([block])).Removed.ShouldBe(0);
    }

    [Fact]
    public async Task Tarixi_deyisen_rezervasiya_derhal_yenilenir()
    {
        var outcome = await Run([Block("u1", R(10, 14))], new ImportedEvent("u1", R(10, 12)));

        outcome.Added.ShouldBe(1);
        outcome.Removed.ShouldBe(1);
    }

    [Fact]
    public async Task Gun_acmayan_silme_gozlemir()
    {
        // Platforma iki bloku birləşdirib yeni UID verib — günlər yenə doludur.
        var outcome = await Run(
            [Block("a", R(10, 12)), Block("b", R(12, 14))],
            new ImportedEvent("birge", R(10, 14)));

        outcome.Removed.ShouldBe(2);
    }

    [Fact]
    public async Task Kecmis_rezervasiya_derhal_silinir()
    {
        (await Run([Block("kohne", R(1, 5))])).Removed.ShouldBe(1);
    }

    [Theory]
    [InlineData(RemovalGuard.MaxRemovals, RemovalGuard.MaxRemovals, false)]
    [InlineData(RemovalGuard.MaxRemovals + 1, 0, true)]
    public async Task Cox_silme_birden_olanda_dayandirilir(int count, int removed, bool halted)
    {
        var blocks = Enumerable.Range(0, count).Select(i => Block($"u{i}", R(10 + i, 11 + i))).ToList();

        await Run(blocks);
        await Run(blocks);
        var outcome = await Run(blocks);

        outcome.Removed.ShouldBe(removed);
        outcome.RemovalsHalted.ShouldBe(halted);
    }

    [Fact]
    public async Task Ugursuz_cekilis_bloklara_toxunmur()
    {
        await _useCase.ExecuteAsync(Listing, ImportOutcome.Failure(Listing, "timeout"));

        _writer.Applied.ShouldBeEmpty();
        _writer.Failures.ShouldBe(["timeout"]);
    }
}
