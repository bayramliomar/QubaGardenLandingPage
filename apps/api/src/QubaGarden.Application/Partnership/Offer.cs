using System.Net.Mail;
using QubaGarden.Domain.Chat;

namespace QubaGarden.Application.Partnership;

/// <summary>"Əməkdaşlıq" səhifəsindən yazılmış, yoxlanmış təklif.</summary>
public sealed record Offer
{
    private const int MaxNameLength = 80;

    private const int MaxTextLength = 1000;

    private const int MaxEmailLength = 254;

    /// <summary>Saytdakı mövzular və məktubdakı adları.</summary>
    private static readonly Dictionary<string, string> Topics = new(StringComparer.Ordinal)
    {
        ["rental"] = "Kirayə evinizi inkişaf etdirək",
        ["digital"] = "Sayt və proqramlar",
        ["together"] = "Bizim evlə əməkdaşlıq",
    };

    private Offer(string topic, string name, string email, string text) =>
        (Topic, Name, Email, Text) = (topic, name, email, text);

    public string Topic { get; }

    public string Name { get; }

    public string Email { get; }

    public string Text { get; }

    /// <returns>Nəsə çatmırsa və ya həddi keçirsə, <c>null</c>.</returns>
    public static Offer? TryCreate(string? topic, string? name, string? email, string? text)
    {
        name = Conversation.Clean(name).ReplaceLineEndings(" ");
        text = Conversation.Clean(text);
        email = email?.Trim() ?? string.Empty;

        return Topics.TryGetValue(topic ?? string.Empty, out var title)
            && name.Length is > 0 and <= MaxNameLength
            && text.Length is > 0 and <= MaxTextLength
            && IsEmail(email)
                ? new Offer(title, name, email, text)
                : null;
    }

    /// <summary>Tək bir ünvan: ad, vergül və ya yeni sətirlə məktuba başqa alan qoşmaq olmur.</summary>
    private static bool IsEmail(string text) =>
        text.Length is > 0 and <= MaxEmailLength
        && text.All(letter => char.IsAscii(letter) && !char.IsControl(letter) && letter is not (' ' or ',' or ';' or '<' or '>' or '"'))
        && MailAddress.TryCreate(text, out var address)
        && address.Address == text
        && address.Host.Contains('.', StringComparison.Ordinal);
}
