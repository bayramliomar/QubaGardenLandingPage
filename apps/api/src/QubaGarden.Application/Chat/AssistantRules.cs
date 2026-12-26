using System.Text;

namespace QubaGarden.Application.Chat;

/// <summary>Köməkçinin hər sualda oxuduğu mətn. Ayrıca axtarış bazası yoxdur: hamısı bir neçə səhifədir.</summary>
/// <remarks>Evin faktları <c>assistant-facts.md</c>-dədir və saytın öz mətnləri ilə testdə tutuşdurulur.</remarks>
public static class AssistantRules
{
    private static readonly string Facts = Read("assistant-facts.md");

    /// <param name="notes">Sahibkarın paneldə yazdığı qaydalar.</param>
    /// <param name="siteTexts">Paneldən dəyişdirilmiş sayt mətnləri.</param>
    public static string Write(DateOnly today, string notes, IReadOnlyDictionary<string, string> siteTexts)
    {
        ArgumentNullException.ThrowIfNull(notes);
        ArgumentNullException.ThrowIfNull(siteTexts);

        var rules = new StringBuilder(Facts);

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
        return rules.Append(System.Globalization.CultureInfo.InvariantCulture, $"\nToday is {today:yyyy-MM-dd}, {today.DayOfWeek}, in Azerbaijan.\n").ToString();
    }

    private static string Read(string name)
    {
        using var stream = typeof(AssistantRules).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"{name} tapılmadı.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n");
    }
}
