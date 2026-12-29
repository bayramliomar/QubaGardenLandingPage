namespace QubaGarden.Bot;

/// <summary>Yazı xanasının altında həmişə görünən düymələr. Sahibkar əmr yazmır, basır.</summary>
public static class BotMenu
{
    /// <summary>Siyahı dəyişəndə artırılır: bot yeni düymələri özü göndərir.</summary>
    public const int Version = 1;

    private static readonly (string Command, string Label, string Description)[] Items =
    [
        ("/link", "🔗 Panelin linki", "60 saniyə sonra silinir"),
        ("/status", "🩺 Vəziyyət", "nə işləyir, təqvimlər nə vaxt oxunub"),
        ("/bookings", "📒 Rezervasiyalar", "Qubi ilə gələnlər: ad, telefon, günlər, qalıq"),
        ("/income", "💵 Gəlir", "bu gün, bu həftə, bu ay, cəmi"),
        ("/stats", "📊 Statistika", "sayta neçə nəfər girib, Qubinin söhbətləri"),
        ("/visitors", "👣 Son girişlər", "son 5 nəfər nəyə baxıb"),
        ("/blocked", "⛔ Bloklu ünvanlar", "panelin bağlandığı internet ünvanları"),
    ];

    public static IReadOnlyList<string> Labels { get; } = [.. Items.Select(item => item.Label)];

    public static string Help { get; } =
        "Lazım olan düyməni basın, aşağıdadır:\n\n" + string.Join('\n', Items.Select(item => $"{item.Label}: {item.Description}"));

    /// <summary>Düymənin yazısını əmrə çevirir. Əmri əl ilə yazmaq da olur.</summary>
    public static string CommandOf(string text) =>
        Items.FirstOrDefault(item => item.Label == text).Command ?? text;
}
