using QubaGarden.Domain.Visits;

namespace QubaGarden.Application.Visits;

/// <summary>Statistikadakı kodların adları — panel və bot üçün eynidir.</summary>
public static class VisitNames
{
    private static readonly Dictionary<string, string> Actions = new(StringComparer.Ordinal)
    {
        [VisitActions.BookingRequest] = "Tarixlə rezervasiya sorğusu",
        [VisitActions.WhatsApp] = "WhatsApp",
        [VisitActions.Phone] = "Zəng",
        [VisitActions.Airbnb] = "Airbnb-yə keçid",
        [VisitActions.Instagram] = "Instagram-a keçid",
        [VisitActions.Map] = "Xəritə",
        [VisitActions.Dates] = "Təqvimdə tarix seçmək",
        [VisitActions.Floor] = "Mərtəbə seçmək",
        [VisitActions.Photos] = "Mərtəbənin şəkillərinə baxmaq",
        [VisitActions.RoomPhotos] = "Otağın şəkillərinə baxmaq",
        [VisitActions.Video] = "Videoya baxmaq",
        [VisitActions.Model] = "3D evi gəzmək",
        [VisitActions.ModelFullScreen] = "3D evi tam ekranda açmaq",
        [VisitActions.Chat] = "Söhbət botuna sual vermək",
    };

    private static readonly Dictionary<string, string> Sections = new(StringComparer.Ordinal)
    {
        ["hero"] = "Ana səhifə",
        ["booking"] = "Rezervasiya bölməsi",
        ["floors"] = "Evimiz bölməsi",
        ["about"] = "Haqqımızda bölməsi",
        ["amenities"] = "İmkanlar bölməsi",
        ["whyus"] = "Niyə bizi seçməlisiniz bölməsi",
        ["location"] = "Yer və yol bölməsi",
        ["partnership"] = "Əməkdaşlıq səhifəsi",
        ["privacy"] = "Məxfilik səhifəsi",
    };

    private static readonly Dictionary<string, string> Countries = new(StringComparer.Ordinal)
    {
        ["AZ"] = "Azərbaycan", ["TR"] = "Türkiyə", ["RU"] = "Rusiya", ["GE"] = "Gürcüstan", ["KZ"] = "Qazaxıstan",
        ["UZ"] = "Özbəkistan", ["TM"] = "Türkmənistan", ["KG"] = "Qırğızıstan", ["UA"] = "Ukrayna", ["BY"] = "Belarus",
        ["IR"] = "İran", ["IL"] = "İsrail", ["AE"] = "BƏƏ", ["SA"] = "Səudiyyə Ərəbistanı", ["QA"] = "Qətər",
        ["KW"] = "Küveyt", ["BH"] = "Bəhreyn", ["OM"] = "Oman", ["IQ"] = "İraq", ["EG"] = "Misir",
        ["IN"] = "Hindistan", ["PK"] = "Pakistan", ["CN"] = "Çin", ["US"] = "ABŞ", ["CA"] = "Kanada",
        ["GB"] = "Böyük Britaniya", ["DE"] = "Almaniya", ["FR"] = "Fransa", ["IT"] = "İtaliya", ["ES"] = "İspaniya",
        ["NL"] = "Niderland", ["PL"] = "Polşa",
    };

    /// <summary>Siyahıda olmayan ölkə kodu ilə göstərilir.</summary>
    public static string OfCountry(string? code) => code is null ? "Məlum deyil" : Countries.GetValueOrDefault(code, code);

    /// <summary>Addım mərtəbəyə aid deyilsə <c>null</c>.</summary>
    public static string? OfFloor(string? code) => code switch
    {
        "floor1" => "1-ci mərtəbə",
        "floor2" => "2-ci mərtəbə",
        "whole" => "bütöv ev",
        _ => null,
    };

    public static string OfSection(string code) => Sections.GetValueOrDefault(code, code);

    public static string OfAction(string? code) => code is null ? string.Empty : Actions.GetValueOrDefault(code, code);
}
