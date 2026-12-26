using QubaGarden.Domain.Common;
using QubaGarden.Infrastructure.Calendar;
using Shouldly;
using Xunit;

namespace QubaGarden.Integration.Tests.Calendar;

/// <summary>
/// iCal parse testləri — xarici resurs tələb etmir, yalnız mətn üzərində işləyir.
/// <c>Infrastructure</c> kodunu yoxladığına görə bu layihədədir
/// (ayrıca <c>Infrastructure.Tests</c> layihəsi ARCHITECTURE.md-də nəzərdə tutulmayıb).
/// </summary>
public sealed class IcsParserTests
{
    private static readonly IcsParser Parser = new();

    private static string Wrap(string body) =>
        $"BEGIN:VCALENDAR\r\nVERSION:2.0\r\nPRODID:-//Test//EN\r\n{body}\r\nEND:VCALENDAR\r\n";

    private static DateOnly D(int year, int month, int day) => new(year, month, day);

    // ── Platformanın öz rezervasiyası olmayan bloklar ─────────────────────

    [Theory]
    [InlineData("Airbnb (Not available)", 0)]
    [InlineData("Blocked", 0)]
    [InlineData("Reserved", 1)]
    [InlineData("Reserved - Qonaq", 1)]
    [InlineData("CLOSED - Not available", 1)] // Booking öz rezervasiyasını belə yazır.
    [InlineData("Naməlum mətn", 1)] // Tanınmayan hadisə günü bağlı saxlayır.
    public void Basqa_teqvimden_gelen_gunler_buraxilir(string summary, int expected)
    {
        var ics = Wrap($"BEGIN:VEVENT\r\nDTSTART;VALUE=DATE:20270110\r\nDTEND;VALUE=DATE:20270112\r\nUID:u1\r\nSUMMARY:{summary}\r\nEND:VEVENT");

        Parser.Parse(ics).Count.ShouldBe(expected);
    }

    // ── Airbnb formatı ────────────────────────────────────────────────────

    [Fact]
    public void Airbnb_butun_gun_hadisesi_oxunur()
    {
        var ics = Wrap("""
            BEGIN:VEVENT
            DTSTART;VALUE=DATE:20270110
            DTEND;VALUE=DATE:20270112
            UID:1721700918778425393-abc
            SUMMARY:Reserved
            END:VEVENT
            """);

        var events = Parser.Parse(ics);

        events.ShouldHaveSingleItem();
        events[0].Uid.ShouldBe("1721700918778425393-abc");
        events[0].Range.Start.ShouldBe(D(2027, 1, 10));
        events[0].Range.End.ShouldBe(D(2027, 1, 12));
        events[0].Range.Nights.ShouldBe(2);
    }

    [Fact]
    public void Booking_saatli_hadisesinde_saat_atilir()
    {
        // Çıxış 3 fevral saat 11:00 — yəni son dolu gecə 2 fevraldır.
        // Yarıaçıq aralıq [1 fev, 3 fev) məhz bunu bildirir.
        var ics = Wrap("""
            BEGIN:VEVENT
            DTSTART:20270201T140000Z
            DTEND:20270203T110000Z
            UID:booking-xyz
            END:VEVENT
            """);

        var events = Parser.Parse(ics);

        events.ShouldHaveSingleItem();
        events[0].Range.Start.ShouldBe(D(2027, 2, 1));
        events[0].Range.End.ShouldBe(D(2027, 2, 3));
    }

    [Fact]
    public void Cox_hadise_oxunur()
    {
        var ics = Wrap("""
            BEGIN:VEVENT
            DTSTART;VALUE=DATE:20270110
            DTEND;VALUE=DATE:20270112
            UID:bir
            END:VEVENT
            BEGIN:VEVENT
            DTSTART;VALUE=DATE:20270220
            DTEND;VALUE=DATE:20270225
            UID:iki
            END:VEVENT
            """);

        Parser.Parse(ics).Select(e => e.Uid).ShouldBe(["bir", "iki"], ignoreOrder: true);
    }

    // ── Atılan hadisələr ──────────────────────────────────────────────────

    [Fact]
    public void Legv_olunmus_hadise_atilir()
    {
        var ics = Wrap("""
            BEGIN:VEVENT
            DTSTART;VALUE=DATE:20270110
            DTEND;VALUE=DATE:20270112
            UID:legv
            STATUS:CANCELLED
            END:VEVENT
            """);

        Parser.Parse(ics).ShouldBeEmpty("ləğv olunmuş hadisə dolu gün yaratmır");
    }

    [Fact]
    public void Uidsiz_hadise_atilir()
    {
        // Ical.Net UID olmayanda təsadüfi GUID uydurur və o, hər yükləmədə dəyişir.
        // Qəbul edilsəydi, blok hər çəkilişdə silinib yenidən yaradılardı.
        var ics = Wrap("""
            BEGIN:VEVENT
            DTSTART;VALUE=DATE:20270110
            DTEND;VALUE=DATE:20270112
            END:VEVENT
            """);

        Parser.Parse(ics).ShouldBeEmpty();
    }

    // ── Sərhəd halları ────────────────────────────────────────────────────

    [Fact]
    public void Dtend_yoxdursa_bir_gece_sayilir()
    {
        var ics = Wrap("""
            BEGIN:VEVENT
            DTSTART;VALUE=DATE:20270401
            UID:tek-gece
            END:VEVENT
            """);

        var events = Parser.Parse(ics);

        events.ShouldHaveSingleItem();
        events[0].Range.ShouldBe(new DateRange(D(2027, 4, 1), D(2027, 4, 2)));
    }

    [Fact]
    public void Sifir_uzunluqlu_hadise_bir_geceye_yuvarlaqlasir()
    {
        // Atmaq olmaz — platforma o günü dolu sayır.
        var ics = Wrap("""
            BEGIN:VEVENT
            DTSTART;VALUE=DATE:20270401
            DTEND;VALUE=DATE:20270401
            UID:sifir
            END:VEVENT
            """);

        var events = Parser.Parse(ics);

        events.ShouldHaveSingleItem();
        events[0].Range.Nights.ShouldBe(1);
    }

    [Fact]
    public void Bos_metn_bos_siyahi_verir()
    {
        Parser.Parse("").ShouldBeEmpty();
        Parser.Parse("   ").ShouldBeEmpty();
    }

    [Fact]
    public void Hadisesiz_tequim_bos_siyahi_verir()
    {
        Parser.Parse(Wrap("")).ShouldBeEmpty();
    }

    [Fact]
    public void Qatlanmis_setirler_birlesdirilir()
    {
        // RFC 5545: 75 simvoldan uzun sətirlər boşluqla davam etdirilir.
        var ics = Wrap("""
            BEGIN:VEVENT
            DTSTART;VALUE=DATE:20270110
            DTEND;VALUE=DATE:20270112
            UID:cox-uzun-identifikator-
             davami-burada
            END:VEVENT
            """);

        var events = Parser.Parse(ics);

        events.ShouldHaveSingleItem();
        events[0].Uid.ShouldBe("cox-uzun-identifikator-davami-burada");
    }

    [Fact]
    public void Uydurulmus_uid_qebul_edilmir_ve_uid_olanlar_qalir()
    {
        // Eyni feed-də biri UID-li, biri UID-siz: yalnız birincisi keçməlidir.
        var ics = Wrap("""
            BEGIN:VEVENT
            DTSTART;VALUE=DATE:20270110
            DTEND;VALUE=DATE:20270112
            UID:hequqi-uid
            END:VEVENT
            BEGIN:VEVENT
            DTSTART;VALUE=DATE:20270220
            DTEND;VALUE=DATE:20270225
            END:VEVENT
            """);

        var events = Parser.Parse(ics);

        events.ShouldHaveSingleItem();
        events[0].Uid.ShouldBe("hequqi-uid");
    }

    [Fact]
    public void Eyni_feed_iki_defe_oxunanda_eyni_neticeni_verir()
    {
        // Sabitlik vacibdir: nəticə dəyişsə, dəyişməyən rezervasiya
        // hər çəkilişdə "yeni" sayılardı.
        var ics = Wrap("""
            BEGIN:VEVENT
            DTSTART;VALUE=DATE:20270110
            DTEND;VALUE=DATE:20270112
            UID:sabit
            END:VEVENT
            """);

        Parser.Parse(ics).ShouldBe(Parser.Parse(ics));
    }

    [Fact]
    public void Menbeyi_bilinmeyen_bagli_gunler_birlesdirilib_ayrica_oxunur()
    {
        // 2027 yanvarın real halı: Booking rezervasiyanı qısa verir, VRBO qalan gecəni "Blocked" göstərir.
        var ics = Wrap("""
            BEGIN:VEVENT
            DTSTART;VALUE=DATE:20261231
            DTEND;VALUE=DATE:20270102
            SUMMARY:Blocked
            UID:a
            END:VEVENT
            BEGIN:VEVENT
            DTSTART;VALUE=DATE:20270102
            DTEND;VALUE=DATE:20270103
            SUMMARY:Blocked
            END:VEVENT
            BEGIN:VEVENT
            DTSTART;VALUE=DATE:20270110
            DTEND;VALUE=DATE:20270112
            SUMMARY:Reserved
            UID:b
            END:VEVENT
            """);

        Parser.ParseClosures(ics).ShouldBe([new DateRange(new DateOnly(2026, 12, 31), new DateOnly(2027, 1, 3))]);
        Parser.Parse(ics).ShouldHaveSingleItem().Uid.ShouldBe("b");
    }

    [Fact]
    public void Pozuq_metn_istisna_atir()
    {
        // Yarımçıq nəticə qaytarmaq təhlükəlidir: oxunmamış hadisə
        // "ləğv olunub" kimi görünüb dolu günü açardı.
        Should.Throw<FormatException>(() => Parser.Parse("bu ümumiyyətlə iCal deyil"));
    }

    [Fact]
    public void Null_metn_redd_edilir()
    {
        Should.Throw<ArgumentNullException>(() => Parser.Parse(null!));
    }
}
