using System.Globalization;
using System.Text.RegularExpressions;

namespace QubaGarden.Application.Chat;

/// <summary>Köməkçinin cavabını qonağa getməzdən əvvəl yoxlayır.</summary>
/// <remarks>
/// Modelə yazılan qaydanı ağıllı mətnlə aşmaq olar, bu kodu yox. Yalnız dəqiq tanınanı tutur: rəqəmlə yazılmış qiymət,
/// yad link və nömrə, daxili təlimatın mətni. Sözlə yazılmış yalanı tutmur — onun üçün qaydalar və günlərin ayrıca kartı var.
/// </remarks>
public static partial class AnswerGuard
{
    /// <summary>Təlimatdan bu qədər hərfin eynilə təkrarı təsadüf deyil.</summary>
    private const int LeakLength = 60;

    private const string Currency = @"₼|\$|€|£|₽|azn\b|manat|манат|dollar|доллар|usd\b|eur\b|euro|avro|евро|rub|руб|دولار|مانات|منات|يورو|درهم|ريال|روبل|دينار|جنيه";

    [GeneratedRegex($@"(?<amount>\d[\d\s.,]*)(?:{Currency})|(?:{Currency})\s*(?<amount>\d[\d.,]*)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Money { get; }

    [GeneratedRegex(@"(?<![\w.@-])(?:[a-z0-9-]+\.)+(?:com|net|org|az|ru|me|io|info|link|site|online|shop|app|xyz|top|co|ly|gg|tr|ge)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Host { get; }

    [GeneratedRegex(@"[a-z][a-z0-9+]*://(?<host>[^\s/?#]*)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Link { get; }

    [GeneratedRegex(@"\+\d[\d\s()-]{7,}\d")]
    private static partial Regex Phone { get; }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces { get; }

    private static readonly string[] AllowedHosts = ["qubagarden.com", "google.com", "airbnb.com", "booking.com", "vrbo.com", "instagram.com"];

    /// <summary>Təlimatdakı bölmə və alət adları: qonağa lazım deyil.</summary>
    private static readonly string[] Internals = ["check_stay", "ask_discount", "how_to_answer", "free_days", "owner_rules", "site_texts", "<limits", "<facts", "<security"];

    /// <param name="answer">Modelin yazdığı mətn.</param>
    /// <param name="rules">Modelə verilən qaydalar: orada olan məbləğ və nömrə cavabda da ola bilər.</param>
    /// <param name="knownAmounts">Bu söhbətdə kodun dediyi qiymətlər.</param>
    public static bool IsSafe(string answer, string rules, string knownAmounts = "")
    {
        ArgumentNullException.ThrowIfNull(answer);
        ArgumentNullException.ThrowIfNull(rules);

        return !Internals.Any(name => answer.Contains(name, StringComparison.OrdinalIgnoreCase))
            && Amounts(answer).IsSubsetOf(Amounts($"{rules}\n{knownAmounts}"))
            && Host.Matches(answer).Select(match => match.Value).All(IsAllowed)
            && Link.Matches(answer).Select(match => match.Groups["host"].Value).All(IsAllowed)
            && Phone.Matches(answer).Select(match => Digits(match.Value)).ToHashSet().IsSubsetOf(Phone.Matches(rules).Select(match => Digits(match.Value)))
            && !Repeats(answer, rules);
    }

    private static HashSet<string> Amounts(string text) => [.. Money.Matches(text).Select(match => Digits(match.Groups["amount"].Value))];

    /// <summary>Ərəb rəqəmləri (٥٠) də adi rəqəm kimi oxunur.</summary>
    private static string Digits(string text) => string.Concat(text.Select(CharUnicodeInfo.GetDecimalDigitValue).Where(digit => digit >= 0));

    private static bool IsAllowed(string host) => AllowedHosts.Any(allowed =>
        host.Equals(allowed, StringComparison.OrdinalIgnoreCase) || host.EndsWith($".{allowed}", StringComparison.OrdinalIgnoreCase));

    /// <summary>Evin faktları və köməkçinin özünü tanıtdığı ilk cümlə sirr deyil; aralarındakı hissə iş təlimatıdır.</summary>
    private static bool Repeats(string answer, string rules)
    {
        var start = Math.Max(0, rules.IndexOf("<how_to_answer>", StringComparison.Ordinal));
        var facts = rules.IndexOf("<facts>", StringComparison.Ordinal);
        var instructions = Spaces.Replace(facts < 0 ? string.Empty : rules[start..facts], " ");
        var text = Spaces.Replace(answer, " ");

        return Enumerable.Range(0, Math.Max(0, text.Length - LeakLength + 1))
            .Any(from => instructions.Contains(text.Substring(from, LeakLength), StringComparison.OrdinalIgnoreCase));
    }
}
