using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;
using Shouldly;
using Xunit;

namespace QubaGarden.Domain.Tests.Calendar;

public sealed class CalendarBlockTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateRange Range = new(new DateOnly(2027, 3, 10), new DateOnly(2027, 3, 14));

    [Fact]
    public void Manual_blok_kanal_menbeyi_dasimamalidir()
    {
        var block = CalendarBlock.CreateManual(UnitId.Floor1, Range, "omar", Now, "WhatsApp sifarişi");

        block.Source.ShouldBe(BlockSource.Manual);
        block.SourceChannel.ShouldBeNull();
        block.ExternalUid.ShouldBeNull();
        block.CreatedBy.ShouldBe("omar");
        block.Note.ShouldBe("WhatsApp sifarişi");
    }

    [Fact]
    public void Manual_bloku_sinxronizasiya_silə_bilmez()
    {
        CalendarBlock.CreateManual(UnitId.Floor1, Range, "omar", Now)
            .IsOwnedBySync.ShouldBeFalse();
    }

    [Fact]
    public void Idxal_edilmis_bloku_sinxronizasiya_idare_edir()
    {
        CalendarBlock.CreateImported(UnitId.Floor1, Range, Channel.Airbnb, "uid-1", Now)
            .IsOwnedBySync.ShouldBeTrue();
    }

    [Fact]
    public void Idxal_edilmis_blok_uid_tələb_edir()
    {
        var act = () => CalendarBlock.CreateImported(UnitId.Floor1, Range, Channel.Airbnb, "  ", Now);
        Should.Throw<ArgumentException>(act);
    }

    [Fact]
    public void Direct_kanaldan_idxal_qadagandir()
    {
        // Direct = telefon/WhatsApp. Onun feed-i yoxdur, manual blok olmalıdır.
        var act = () => CalendarBlock.CreateImported(UnitId.Floor1, Range, Channel.Direct, "uid-1", Now);
        Should.Throw<DomainException>(act);
    }

    [Fact]
    public void Namelum_kanal_redd_edilir()
    {
        var act = () => CalendarBlock.CreateImported(UnitId.Floor1, Range, (Channel)99, "uid-1", Now);
        Should.Throw<DomainException>(act);
    }

    [Fact]
    public void Namelum_bolme_redd_edilir()
    {
        var act = () => CalendarBlock.CreateManual((UnitId)99, Range, "omar", Now);
        Should.Throw<DomainException>(act);
    }

    [Fact]
    public void Yaradan_bos_ola_bilmez()
    {
        var act = () => CalendarBlock.CreateManual(UnitId.Floor1, Range, "  ", Now);
        Should.Throw<ArgumentException>(act);
    }

    // ---- ADR-0004: export feed-i hədəfin öz bloklarını çıxarır ----

    [Fact]
    public void Blok_oz_kanalindan_geldiyini_bilir()
    {
        var fromAirbnb = CalendarBlock.CreateImported(UnitId.Floor1, Range, Channel.Airbnb, "uid-1", Now);

        fromAirbnb.OriginatesFrom(Channel.Airbnb).ShouldBeTrue();
        fromAirbnb.OriginatesFrom(Channel.Booking).ShouldBeFalse();
        fromAirbnb.OriginatesFrom(Channel.Vrbo).ShouldBeFalse();
    }

    [Fact]
    public void Manual_blok_hec_bir_kanaldan_gelmir()
    {
        // Nəticə: manual bloklar HƏR platformaya göndərilir. Elə də olmalıdır —
        // telefonla gələn sifariş hər yerdə bağlanmalıdır.
        var manual = CalendarBlock.CreateManual(UnitId.Floor1, Range, "omar", Now);

        manual.OriginatesFrom(Channel.Airbnb).ShouldBeFalse();
        manual.OriginatesFrom(Channel.Booking).ShouldBeFalse();
        manual.OriginatesFrom(Channel.Vrbo).ShouldBeFalse();
        manual.OriginatesFrom(Channel.Direct).ShouldBeFalse();
    }

    [Fact]
    public void Id_zamana_gore_siralanir()
    {
        // UUIDv7 — DB indeksində ardıcıl yazılır, fraqmentasiya yaratmır.
        var earlier = CalendarBlock.CreateManual(UnitId.Floor1, Range, "omar", Now);
        var later = CalendarBlock.CreateManual(UnitId.Floor1, Range, "omar", Now.AddMinutes(5));

        earlier.Id.CompareTo(later.Id).ShouldBeLessThan(0);
    }

    [Fact]
    public void Enum_deyerleri_dondurulub()
    {
        ((int)Channel.Airbnb).ShouldBe(1);
        ((int)Channel.Booking).ShouldBe(2);
        ((int)Channel.Vrbo).ShouldBe(3);
        ((int)Channel.Direct).ShouldBe(4);
        ((int)BlockSource.Manual).ShouldBe(1);
        ((int)BlockSource.Imported).ShouldBe(2);
    }
}
