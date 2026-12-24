using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Calendar;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;
using Shouldly;

namespace QubaGarden.Application.Tests;

public sealed class ManualBlocksTests
{
    /// <summary>Bakıda artıq 2 yanvardır, UTC-də hələ 1-i.</summary>
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 21, 0, 0, TimeSpan.Zero);

    private readonly Store _store = new();

    private readonly FixedTime _time = new();

    private ManualBlocks Sut => new(_store, _store, _time);

    private static DateRange Days(int start, int end) => new(new DateOnly(2027, 1, start), new DateOnly(2027, 1, end));

    private Task<bool> CloseAsync(DateRange range, bool confirmed = false) =>
        Sut.CloseAsync(UnitId.Floor1, range, "qeyd", confirmed, "admin");

    private Task<bool> OpenAsync(DateRange range) => Sut.OpenAsync(UnitId.Floor1, range, longRangeConfirmed: false, "admin");

    [Fact]
    public async Task Baglama_yalniz_bos_qalan_gunleri_elave_edir()
    {
        await CloseAsync(Days(10, 12));
        (await CloseAsync(Days(9, 14))).ShouldBeTrue();

        _store.Blocks.Select(b => b.Range).Order().ShouldBe([Days(9, 10), Days(10, 12), Days(12, 14)]);
        (await CloseAsync(Days(9, 14))).ShouldBeFalse();
        _store.Audit.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Acma_secilmis_gunu_acir_qalanini_saxlayir()
    {
        await CloseAsync(Days(10, 15));

        (await OpenAsync(Days(12, 13))).ShouldBeTrue();

        _store.Blocks.Select(b => b.Range).Order().ShouldBe([Days(10, 12), Days(13, 15)]);
        _store.Blocks.ShouldAllBe(b => b.Note == "qeyd");
    }

    [Fact]
    public async Task Platformanin_rezervasiyasi_acilmir()
    {
        var booking = CalendarBlock.CreateImported(UnitId.Floor1, Days(10, 12), Channel.Airbnb, "u", Now);
        _store.Blocks.Add(booking);

        (await OpenAsync(Days(10, 12))).ShouldBeFalse();

        _store.Blocks.ShouldBe([booking]);
    }

    [Fact]
    public async Task Yeddi_geceden_uzun_araliq_tesdiqsiz_baglanmir()
    {
        await Should.ThrowAsync<DomainException>(() => CloseAsync(Days(10, 18)));
        _store.Blocks.ShouldBeEmpty();

        (await CloseAsync(Days(10, 18), confirmed: true)).ShouldBeTrue();
        await Should.ThrowAsync<DomainException>(() => OpenAsync(Days(10, 18)));
    }

    [Fact]
    public async Task Baki_vaxti_ile_kecmis_gun_deyismir()
    {
        await Should.ThrowAsync<DomainException>(() => CloseAsync(Days(1, 3)));
        (await CloseAsync(Days(2, 3))).ShouldBeTrue();
    }

    [Fact]
    public async Task Geri_alma_yalniz_teze_baglananlari_acir()
    {
        await CloseAsync(Days(10, 12));
        _time.Time = Now.AddMinutes(5);
        await CloseAsync(Days(9, 14));

        (await Sut.UndoCloseAsync(UnitId.Floor1, Days(9, 14), "admin")).ShouldBeTrue();

        _store.Blocks.Select(b => b.Range).ShouldBe([Days(10, 12)]);
        (await Sut.UndoCloseAsync(UnitId.Floor1, Days(9, 14), "admin")).ShouldBeFalse();
    }

    [Fact]
    public async Task Acma_yalniz_artiq_gorunen_baglamada_gozleyir()
    {
        (await Sut.NeedsHoldAsync(UnitId.Floor1, Days(10, 12), longRangeConfirmed: false)).ShouldBeNull();

        await CloseAsync(Days(10, 12));
        (await Sut.NeedsHoldAsync(UnitId.Floor1, Days(10, 12), longRangeConfirmed: false)).ShouldBe(false);

        _time.Time = Now.AddMinutes(1);
        (await Sut.NeedsHoldAsync(UnitId.Floor1, Days(10, 12), longRangeConfirmed: false)).ShouldBe(true);
    }

    private sealed class FixedTime : TimeProvider
    {
        public DateTimeOffset Time { get; set; } = Now;

        public override DateTimeOffset GetUtcNow() => Time;
    }

    private sealed class Store : IBlockReader, IManualBlockWriter
    {
        public List<CalendarBlock> Blocks { get; } = [];

        public List<AuditEntry> Audit { get; } = [];

        public Task<IReadOnlyList<CalendarBlock>> GetBlocksAsync(
            IReadOnlyCollection<UnitId> units, DateRange window, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CalendarBlock>>(
                [.. Blocks.Where(b => units.Contains(b.Unit) && b.Range.Overlaps(window))]);

        public Task ApplyAsync(
            IReadOnlyList<CalendarBlock> toAdd, IReadOnlyList<CalendarBlock> toRemove, AuditEntry audit, CancellationToken cancellationToken)
        {
            Blocks.RemoveAll(toRemove.Contains);
            Blocks.AddRange(toAdd);
            Audit.Add(audit);
            return Task.CompletedTask;
        }
    }
}
