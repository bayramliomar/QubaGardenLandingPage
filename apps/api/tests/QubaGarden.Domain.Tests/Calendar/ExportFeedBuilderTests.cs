using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;
using Shouldly;
using Xunit;

namespace QubaGarden.Domain.Tests.Calendar;

/// <summary>
/// ADR-0004 — "kabus blok" dövrəsinin qarşısını alan süzgəc.
/// Bu testlər pozulsa dolu görünən günlər heç vaxt açılmır.
/// </summary>
public sealed class ExportFeedBuilderTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static DateRange R(int start, int end) =>
        new(new DateOnly(2027, 1, start), new DateOnly(2027, 1, end));

    private static CalendarBlock Imported(UnitId unit, DateRange range, Channel channel) =>
        CalendarBlock.CreateImported(unit, range, channel, $"uid-{unit}-{channel}-{range}", Now);

    private static CalendarBlock Manual(UnitId unit, DateRange range) =>
        CalendarBlock.CreateManual(unit, range, "admin", Now);

    // ── Əsas qayda ────────────────────────────────────────────────────────

    [Fact]
    public void Platforma_oz_blokunu_geri_almir()
    {
        CalendarBlock[] blocks = [Imported(UnitId.Floor1, R(10, 12), Channel.Airbnb)];

        ExportFeedBuilder.Build(UnitId.Floor1, Channel.Airbnb, blocks)
            .ShouldBeEmpty("Airbnb öz rezervasiyasını geri idxal etməməlidir");
    }

    [Fact]
    public void Basqa_platformanin_bloku_oturulur()
    {
        CalendarBlock[] blocks = [Imported(UnitId.Floor1, R(10, 12), Channel.Airbnb)];

        ExportFeedBuilder.Build(UnitId.Floor1, Channel.Booking, blocks)
            .ShouldBe([R(10, 12)], "Booking Airbnb rezervasiyasından xəbərdar olmalıdır");

        ExportFeedBuilder.Build(UnitId.Floor1, Channel.Vrbo, blocks)
            .ShouldBe([R(10, 12)]);
    }

    [Fact]
    public void Manual_bloklar_her_platformaya_gedir()
    {
        // Booking-in "Booked and closed dates" ayarını dəyişmək lazım gəlməməsi üçün
        // əl ilə bağlanan günlər də ixrac olunur (ADR-0004).
        CalendarBlock[] blocks = [Manual(UnitId.Floor1, R(10, 12))];

        foreach (var target in (Channel[])[Channel.Airbnb, Channel.Booking, Channel.Vrbo])
        {
            ExportFeedBuilder.Build(UnitId.Floor1, target, blocks)
                .ShouldBe([R(10, 12)], $"{target} üçün manual blok görünməlidir");
        }
    }

    // ── Süzgəc birləşdirmədən əvvəl tətbiq olunur ─────────────────────────

    [Fact]
    public void Hedefin_bloku_cixarilandan_sonra_qalan_gunler_dogru_qalir()
    {
        // Airbnb 10–15, Booking 13–20. Airbnb-yə yalnız Booking hissəsi getməlidir.
        // Əvvəlcə birləşdirsək [10,20) alınardı və Airbnb öz günlərini geri alardı.
        CalendarBlock[] blocks =
        [
            Imported(UnitId.Floor1, R(10, 15), Channel.Airbnb),
            Imported(UnitId.Floor1, R(13, 20), Channel.Booking),
        ];

        ExportFeedBuilder.Build(UnitId.Floor1, Channel.Airbnb, blocks)
            .ShouldBe([R(13, 20)], "yalnız Booking-in bloku qalmalıdır");

        ExportFeedBuilder.Build(UnitId.Floor1, Channel.Booking, blocks)
            .ShouldBe([R(10, 15)]);
    }

    [Fact]
    public void Hedefden_kenar_bloklar_oz_aralarinda_birlesir()
    {
        CalendarBlock[] blocks =
        [
            Imported(UnitId.Floor1, R(10, 13), Channel.Booking),
            Imported(UnitId.Floor1, R(13, 16), Channel.Vrbo),
        ];

        ExportFeedBuilder.Build(UnitId.Floor1, Channel.Airbnb, blocks)
            .ShouldBe([R(10, 16)], "bitişik aralıqlar tək VEVENT olur");
    }

    // ── Tərkib münasibəti ixracda da işləyir ──────────────────────────────

    [Fact]
    public void Mertebenin_bloku_butun_ev_feedine_dusur()
    {
        CalendarBlock[] blocks = [Imported(UnitId.Floor1, R(10, 12), Channel.Booking)];

        ExportFeedBuilder.Build(UnitId.WholeHouse, Channel.Airbnb, blocks)
            .ShouldBe([R(10, 12)]);
    }

    [Fact]
    public void Butun_evin_bloku_mertebe_feedine_dusur()
    {
        CalendarBlock[] blocks = [Imported(UnitId.WholeHouse, R(10, 12), Channel.Booking)];

        ExportFeedBuilder.Build(UnitId.Floor1, Channel.Airbnb, blocks)
            .ShouldBe([R(10, 12)]);
    }

    [Fact]
    public void Qardasin_bloku_ixracda_da_sizmir()
    {
        CalendarBlock[] blocks = [Imported(UnitId.Floor2, R(10, 12), Channel.Booking)];

        ExportFeedBuilder.Build(UnitId.Floor1, Channel.Airbnb, blocks)
            .ShouldBeEmpty("Floor2 tutulması Floor1 feed-ini bağlamır");
    }

    [Fact]
    public void Hedefin_bloku_basqa_bolmeden_gelse_de_cixarilir()
    {
        // ADR-0004 düsturu süzgəci bölməyə görə yox, mənbəyə görə tətbiq edir:
        // Airbnb-nin Floor1 bloku Airbnb-nin bütün ev feed-ində də görünmür.
        // Bu, Airbnb-nin elanları öz aralarında bağladığına güvənir (ROADMAP 2026-12-20).
        CalendarBlock[] blocks = [Imported(UnitId.Floor1, R(10, 12), Channel.Airbnb)];

        ExportFeedBuilder.Build(UnitId.WholeHouse, Channel.Airbnb, blocks).ShouldBeEmpty();
    }

    // ── Dövrənin tam ssenarisi ────────────────────────────────────────────

    [Fact]
    public void Kabus_blok_dovresi_yaranmir()
    {
        // 1. Airbnb-də 10–12 tutulur, sayt idxal edir.
        CalendarBlock[] afterImport = [Imported(UnitId.Floor1, R(10, 12), Channel.Airbnb)];

        // 2. Sayt Airbnb-yə feed verir — boş olmalıdır, yoxsa Airbnb özünü bloklayar.
        ExportFeedBuilder.Build(UnitId.Floor1, Channel.Airbnb, afterImport).ShouldBeEmpty();

        // 3. Müştəri ləğv edir, sinxronizasiya bloku silir.
        CalendarBlock[] afterCancel = [];

        // 4. Gün hər yerdə açılır — heç bir platforma onu bağlı saxlamır.
        foreach (var target in (Channel[])[Channel.Airbnb, Channel.Booking, Channel.Vrbo])
        {
            ExportFeedBuilder.Build(UnitId.Floor1, target, afterCancel).ShouldBeEmpty();
        }
    }

    // ── Sərhəd halları ────────────────────────────────────────────────────

    [Fact]
    public void Blok_yoxdursa_feed_bosdur()
    {
        ExportFeedBuilder.Build(UnitId.Floor1, Channel.Airbnb, []).ShouldBeEmpty();
    }

    [Fact]
    public void Direct_feed_oxuya_bilmez()
    {
        Should.Throw<DomainException>(
            () => ExportFeedBuilder.Build(UnitId.Floor1, Channel.Direct, []));

        ExportFeedBuilder.CanReceiveFeed(Channel.Direct).ShouldBeFalse();
    }

    [Fact]
    public void Namelum_kanal_rədd_edilir()
    {
        Should.Throw<DomainException>(
            () => ExportFeedBuilder.Build(UnitId.Floor1, (Channel)99, []));

        ExportFeedBuilder.CanReceiveFeed((Channel)99).ShouldBeFalse();
    }

    [Theory]
    [InlineData(Channel.Airbnb)]
    [InlineData(Channel.Booking)]
    [InlineData(Channel.Vrbo)]
    public void Ota_kanallari_feed_oxuya_bilir(Channel channel)
    {
        ExportFeedBuilder.CanReceiveFeed(channel).ShouldBeTrue();
    }
}
