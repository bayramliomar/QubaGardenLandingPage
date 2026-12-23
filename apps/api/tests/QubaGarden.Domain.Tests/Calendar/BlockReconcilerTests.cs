using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;
using Shouldly;
using Xunit;

namespace QubaGarden.Domain.Tests.Calendar;

/// <summary>
/// Sinxronizasiyanın ən təhlükəli hissəsi: nəyin siləcəyinə qərar vermək.
/// Səhv silinmə dolu günü açır, səhv saxlanma boş günü bağlı qoyur.
/// </summary>
public sealed class BlockReconcilerTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static DateRange R(int start, int end) =>
        new(new DateOnly(2027, 1, start), new DateOnly(2027, 1, end));

    private static CalendarBlock Imported(
        string uid,
        DateRange range,
        Channel channel = Channel.Airbnb,
        UnitId unit = UnitId.Floor1) =>
        CalendarBlock.CreateImported(unit, range, channel, uid, Now);

    private static CalendarBlock Manual(DateRange range, UnitId unit = UnitId.Floor1) =>
        CalendarBlock.CreateManual(unit, range, "admin", Now);

    private static ReconciliationPlan Plan(
        IEnumerable<CalendarBlock> existing,
        IEnumerable<ImportedEvent> feed,
        Channel channel = Channel.Airbnb,
        UnitId unit = UnitId.Floor1) =>
        BlockReconciler.Plan(unit, channel, existing, feed);

    // ── Əlavə ─────────────────────────────────────────────────────────────

    [Fact]
    public void Feedde_yeni_hadise_elave_edilir()
    {
        var plan = Plan([], [new ImportedEvent("uid-1", R(10, 12))]);

        plan.ToAdd.ShouldHaveSingleItem();
        plan.ToAdd[0].Uid.ShouldBe("uid-1");
        plan.ToRemove.ShouldBeEmpty();
        plan.HasChanges.ShouldBeTrue();
    }

    [Fact]
    public void Eyni_hadise_tekrar_cekilisde_yeniden_yaradilmir()
    {
        var existing = Imported("uid-1", R(10, 12));

        var plan = Plan([existing], [new ImportedEvent("uid-1", R(10, 12))]);

        plan.ToAdd.ShouldBeEmpty();
        plan.ToRemove.ShouldBeEmpty();
        plan.Unchanged.ShouldHaveSingleItem();
        plan.HasChanges.ShouldBeFalse();
    }

    // ── Silmə ─────────────────────────────────────────────────────────────

    [Fact]
    public void Feedden_itmis_blok_silinir()
    {
        var existing = Imported("uid-1", R(10, 12));

        var plan = Plan([existing], []);

        plan.ToRemove.ShouldHaveSingleItem();
        plan.ToRemove[0].ExternalUid.ShouldBe("uid-1");
    }

    [Fact]
    public void Araligi_deyismis_rezervasiya_evezlenir()
    {
        // Qonaq tarixi uzadıb: 10–12 → 10–14.
        var existing = Imported("uid-1", R(10, 12));

        var plan = Plan([existing], [new ImportedEvent("uid-1", R(10, 14))]);

        plan.ToRemove.ShouldHaveSingleItem();
        plan.ToAdd.ShouldHaveSingleItem();
        plan.ToAdd[0].Range.ShouldBe(R(10, 14));
        plan.Unchanged.ShouldBeEmpty();
    }

    // ── Manual bloklara toxunulmur ────────────────────────────────────────

    [Fact]
    public void Manual_blok_silinmir()
    {
        // Telefonla alınmış sifariş heç bir feed-də görünmür — silinsə gün açılar.
        var manual = Manual(R(10, 12));

        var plan = Plan([manual], []);

        plan.ToRemove.ShouldBeEmpty("manual bloklara sinxronizasiya heç vaxt toxunmur");
    }

    [Fact]
    public void Manual_blok_eyni_gunu_ortse_de_toxunulmur()
    {
        var manual = Manual(R(10, 12));

        var plan = Plan([manual], [new ImportedEvent("uid-1", R(10, 12))]);

        plan.ToRemove.ShouldBeEmpty();
        plan.ToAdd.ShouldHaveSingleItem("idxal bloku ayrıca yaranır, manual blok yerində qalır");
    }

    // ── Kanal sərhədi ─────────────────────────────────────────────────────

    [Fact]
    public void Basqa_kanalin_bloku_silinmir()
    {
        // Airbnb feed-i Booking-in vəziyyətindən xəbərsizdir.
        var booking = Imported("uid-booking", R(10, 12), Channel.Booking);

        var plan = Plan([booking], [], Channel.Airbnb);

        plan.ToRemove.ShouldBeEmpty();
    }

    [Fact]
    public void Basqa_bolmenin_bloku_silinmir()
    {
        var floor2 = Imported("uid-1", R(10, 12), Channel.Airbnb, UnitId.Floor2);

        var plan = Plan([floor2], [], Channel.Airbnb, UnitId.Floor1);

        plan.ToRemove.ShouldBeEmpty();
    }

    [Fact]
    public void Eyni_uid_basqa_kanalda_qarisdirilmir()
    {
        // İki platforma eyni UID verə bilər — kanal ayrı-seçkiliyi vacibdir.
        var airbnb = Imported("uid-1", R(10, 12), Channel.Airbnb);
        var booking = Imported("uid-1", R(20, 22), Channel.Booking);

        var plan = Plan([airbnb, booking], [new ImportedEvent("uid-1", R(10, 12))], Channel.Airbnb);

        plan.Unchanged.ShouldHaveSingleItem();
        plan.ToRemove.ShouldBeEmpty();
        plan.ToAdd.ShouldBeEmpty();
    }

    // ── Qarışıq ssenari ───────────────────────────────────────────────────

    [Fact]
    public void Elave_silme_ve_dəyismeyen_bir_planda_birlesir()
    {
        CalendarBlock[] existing =
        [
            Imported("qalir", R(5, 7)),
            Imported("silinir", R(10, 12)),
            Manual(R(25, 27)),
        ];

        ImportedEvent[] feed =
        [
            new("qalir", R(5, 7)),
            new("yeni", R(20, 22)),
        ];

        var plan = Plan(existing, feed);

        plan.Unchanged.ShouldHaveSingleItem();
        plan.Unchanged[0].ExternalUid.ShouldBe("qalir");

        plan.ToRemove.ShouldHaveSingleItem();
        plan.ToRemove[0].ExternalUid.ShouldBe("silinir");

        plan.ToAdd.ShouldHaveSingleItem();
        plan.ToAdd[0].Uid.ShouldBe("yeni");
    }

    [Fact]
    public void Bos_feed_ve_bos_baza_bos_plan_verir()
    {
        var plan = Plan([], []);

        plan.HasChanges.ShouldBeFalse();
        plan.ToAdd.ShouldBeEmpty();
        plan.ToRemove.ShouldBeEmpty();
        plan.Unchanged.ShouldBeEmpty();
    }

    // ── Pozuq giriş ───────────────────────────────────────────────────────

    [Fact]
    public void Feedde_tekrarlanan_uid_bir_defe_islenir()
    {
        var plan = Plan([], [new ImportedEvent("uid-1", R(10, 12)), new ImportedEvent("uid-1", R(10, 12))]);

        plan.ToAdd.ShouldHaveSingleItem();
    }

    [Fact]
    public void Bos_uid_qebul_edilmir()
    {
        Should.Throw<DomainException>(() => new ImportedEvent("   ", R(10, 12)));
    }

    [Fact]
    public void Uid_kenar_bosluqlardan_temizlenir()
    {
        var existing = Imported("uid-1", R(10, 12));

        var plan = Plan([existing], [new ImportedEvent("  uid-1  ", R(10, 12))]);

        plan.Unchanged.ShouldHaveSingleItem();
        plan.ToAdd.ShouldBeEmpty();
    }

    [Fact]
    public void Direct_idxal_edilmir()
    {
        Should.Throw<DomainException>(() => Plan([], [], Channel.Direct));
    }

    [Fact]
    public void Namelum_bolme_redd_edilir()
    {
        Should.Throw<DomainException>(() => Plan([], [], Channel.Airbnb, (UnitId)99));
    }

    [Fact]
    public void Plan_hec_bir_bloku_deyismir()
    {
        var existing = Imported("uid-1", R(10, 12));
        var originalRange = existing.Range;

        Plan([existing], [new ImportedEvent("uid-1", R(10, 14))]);

        existing.Range.ShouldBe(originalRange, "plan qurmaq heç nəyi dəyişməməlidir");
    }
}
