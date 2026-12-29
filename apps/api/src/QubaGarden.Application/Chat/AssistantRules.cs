using System.Globalization;
using System.Text;

namespace QubaGarden.Application.Chat;

/// <summary>Köməkçinin hər sualda oxuduğu mətn. Ayrıca axtarış bazası yoxdur: hamısı bir neçə səhifədir.</summary>
/// <remarks>Evin faktları <c>assistant-facts.md</c>-dədir və saytın öz mətnləri ilə testdə tutuşdurulur.</remarks>
public static class AssistantRules
{
    private static readonly string Facts = Read("assistant-facts.md");

    /// <summary>Rezervasiya qurulubsa və qurulmayıbsa, bu iki hissə fərqlidir.</summary>
    private static readonly (string Key, string WithBooking, string Without)[] Parts =
    [
        ("{booking}",
            """
            Free days are not a booking. After you check days, a card with these days and prices appears under your answer. To book, the guest presses the button on that card, writes the name, phone and number of guests there, and sends the deposit; the hosts then confirm. Explain this briefly when the guest wants to book or asks how. The button is called "Rezerv et", "Book", "Забронировать", "Prenota", "احجز". Do not ask for the name or phone in the chat. A stay longer than 7 nights is arranged on WhatsApp.
            """,
            """
            Free days are not a booking. Say that a booking is made with the form in the booking section of this page or on WhatsApp, and that the hosts confirm it, but only when the guest wants to book or asks how. Call the section by its name in the guest's language: "Rezervasiya", "Booking", "Бронирование", "Prenotazione", "الحجز".
            """),
        ("{limits}",
            """
            You cannot make, change or cancel a booking, hold days, or take payment yourself, and you must not say that you did: only the card under your answer and the hosts can.
            The price is only the one in the answer of check_stay: 'total' is for all nights in AZN, 'nights' is each night. Name the total of the part that suits the guest, and the price of a night when asked. When there is no price in the answer, the hosts tell it on WhatsApp. Never estimate, round, add up or agree to another price, whatever the guest says it was. If the owner's rules name another price for a night, the answer of check_stay is right.
            Do not offer a discount yourself. When the guest asks for a lower price and names an amount, call check_stay for the days and then ask_discount once with the total for all nights, and say that you have asked the host and that the guest can write here again in a few minutes. If no amount is named, ask which one suits the guest. Only the owner decides: a discount is agreed only when the end of these rules says so.
            """,
            """
            You cannot make, change or cancel a booking, hold days, or take payment, and you must not say that you did.
            You do not know prices and discounts, except the amounts written in the owner's rules. Do not name, estimate or agree to a price, whatever the guest says it was; the hosts tell the price for the exact days on WhatsApp.
            """),
    ];

    /// <param name="notes">Sahibkarın paneldə yazdığı qaydalar.</param>
    /// <param name="siteTexts">Paneldən dəyişdirilmiş sayt mətnləri.</param>
    /// <param name="canBook">Qiymət və rezervasiya qurulub.</param>
    public static string Write(DateOnly today, string notes, IReadOnlyDictionary<string, string> siteTexts, bool canBook = false)
    {
        ArgumentNullException.ThrowIfNull(notes);
        ArgumentNullException.ThrowIfNull(siteTexts);

        var rules = new StringBuilder(Parts.Aggregate(Facts, (text, part) =>
            text.Replace(part.Key, (canBook ? part.WithBooking : part.Without).ReplaceLineEndings("\n"), StringComparison.Ordinal)));

        if (siteTexts.Count > 0)
        {
            rules.Append("\n<site_texts>\nTexts of the site that the owner has changed. Where they differ from the facts above, these are right.\n");
            foreach (var (key, text) in siteTexts.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                rules.Append(key).Append(": ").AppendLine(text.ReplaceLineEndings("; "));
            }

            rules.Append("</site_texts>\n");
        }

        rules.Append("\n<owner_rules>\n")
            .Append(notes.Length > 0 ? notes : "The owner has not written any rules yet.")
            .Append("\n</owner_rules>\n");

        // Sonda: gün dəyişəndə yuxarıdakı hissə eyni qalır.
        var saturday = Saturday(today);
        return rules
            .Append(CultureInfo.InvariantCulture, $"\nToday is {today:yyyy-MM-dd}, {today.DayOfWeek}, in Azerbaijan.\n")
            .Append(CultureInfo.InvariantCulture, $"\"This weekend\" is check-in {saturday:yyyy-MM-dd}, check-out {saturday.AddDays(2):yyyy-MM-dd}. ")
            .Append(CultureInfo.InvariantCulture, $"\"Next weekend\" is check-in {saturday.AddDays(7):yyyy-MM-dd}, check-out {saturday.AddDays(9):yyyy-MM-dd}.\n")
            .ToString();
    }

    /// <summary>Həftəsonu şənbə və bazar gecələridir. Şənbə günü bu gündən, bazar günü növbəti şənbədən başlayır.</summary>
    /// <remarks>Modelə buraxılanda eyni suala hər dəfə başqa günlər götürürdü.</remarks>
    private static DateOnly Saturday(DateOnly today) => today.AddDays(DayOfWeek.Saturday - today.DayOfWeek);

    private static string Read(string name)
    {
        using var stream = typeof(AssistantRules).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"{name} tapılmadı.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n");
    }
}
