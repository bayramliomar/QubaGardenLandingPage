using QubaGarden.Domain.Chat;
using QubaGarden.Domain.Content;

namespace QubaGarden.Infrastructure.Content;

/// <summary>Panel açılanda saytda olan şəkil və videolar — ilk migration bunları bazaya yazır.</summary>
/// <remarks>Dəyişdirilmir: EF bu siyahını migration ilə tutuşdurur. Məzmun paneldən dəyişir.</remarks>
internal static class DefaultSiteContent
{
    private const string BaseUrl = "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev";

    private static readonly DateTimeOffset SeededAt = new(2026, 12, 24, 0, 0, 0, TimeSpan.Zero);

    private static readonly MediaAsset Cover = Video(1, "cover");
    private static readonly MediaAsset Winter1 = Video(2, "Winter_1");
    private static readonly MediaAsset Winter2 = Video(3, "Winter_2");
    private static readonly MediaAsset Waterfall = Video(4, "waterfall");

    // Saytdakı siyahı ilə eynidir: floor1-14 heç vaxt olmayıb.
    private static readonly MediaAsset[] Floor1 = Gallery(100, "floor1", Enumerable.Range(0, 19).Where(n => n != 14));
    private static readonly MediaAsset[] Floor2 = Gallery(200, "floor2", Enumerable.Range(1, 19));

    public static IEnumerable<MediaAsset> Media => [Cover, Winter1, Winter2, Waterfall, .. Floor1, .. Floor2];

    public static IEnumerable<SiteSection> Sections =>
    [
        Section(SectionKey.Hero, Winter2, Winter1, Cover),
        Section(SectionKey.About, Waterfall),
        Section(SectionKey.Floor1Gallery, Floor1),
        Section(SectionKey.Floor2Gallery, Floor2),
        Section(SectionKey.Floor1Video, Cover),
        Section(SectionKey.Floor2Video, Cover),
        .. Rooms.Select(room => Section(room)),
    ];

    private static IEnumerable<SectionKey> Rooms => Enum.GetValues<SectionKey>().Where(key => key >= SectionKey.Floor1Room1);

    /// <summary>Boşdur: ilkin mətnlər saytın kodundadır.</summary>
    public static IEnumerable<SiteTexts> Texts => Enum.GetValues<TextGroup>().Select(group => SiteTexts.Create(group, SeededAt));

    /// <summary>Sahibkarın 2026-12-26-da dediyi qaydalar. Sonra yalnız paneldən dəyişir: buradakı mətn dəyişsə, migration onun yazdığını silər.</summary>
    public static AssistantNotes Notes => AssistantNotes.Create(
        """
        Giriş saat 14:00-dan, çıxış 12:00-a qədər.
        Gəliş ən geci 22:00-dadır, gələcəyiniz saatı əvvəlcədən yazın.
        Şənlik, ad günü məclisi və bu kimi tədbirlər keçirmək olmaz.
        Hər yaşda uşaqla gəlmək olar. 7 yaşdan böyük uşaq böyük kimi sayılır.
        Uşaq çarpayısı və əlavə yataq yoxdur.
        Bir gecəlik qalmaq olur.
        Evə heyvan buraxılmır.
        Evin içində siqaret çəkmək olmaz, açıq havada olar.
        Manqal, samovar və sac pulsuzdur.
        Səhər yeməyi ödənişlidir. Qiymətini ev sahibi WhatsApp-da deyir.
        Taksi xidməti ödənişlidir və əvvəlcədən deyilməlidir. Qiymətini ev sahibi WhatsApp-da deyir.
        Saytdan və ya WhatsApp-dan edilən rezervasiya üçün 50 AZN beh alınır. Qonaq rezervasiyanı ləğv etsə, beh qaytarılmır, çünki həmin günlər başqa qonağa verilmir.
        Airbnb, Booking.com və VRBO-dan edilən rezervasiyada ləğv qaydası həmin saytda yazılandır.
        """.ReplaceLineEndings("\n"),
        SeededAt);

    private static MediaAsset Video(int id, string name) =>
        MediaAsset.Create(IdOf(id), MediaKind.Video, $"{BaseUrl}/videos/{name}.mp4", 0, SeededAt);

    private static MediaAsset[] Gallery(int firstId, string floor, IEnumerable<int> numbers) =>
    [
        .. numbers.Select(n => MediaAsset.Create(
            IdOf(firstId + n), MediaKind.Image, $"{BaseUrl}/images/{floor}/{floor}-{n}-optimized.jpg", 0, SeededAt)),
    ];

    private static Guid IdOf(int number) => new(number, 0, 0x7000, 0x80, 0, 0, 0, 0, 0, 0, 0);

    private static SiteSection Section(SectionKey key, params MediaAsset[] media) =>
        SiteSection.Create(key, media.Select(m => m.Id), SeededAt);
}
