using System.Globalization;
using System.Text;
using QubaGarden.Domain.Common;

namespace QubaGarden.Domain.Chat;

/// <summary>Saytdakı köməkçi ilə bir söhbət. Vaxtı bitəndə bütövlükdə silinir.</summary>
public sealed class Conversation
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    public const int MaxTextLength = 500;

    /// <summary>Uzun söhbətin hər cavabı bahalaşır: hər dəfə hamısı yenidən oxunur.</summary>
    public const int MaxGuestMessages = 30;

    private readonly List<ChatMessage> _messages = [];

    private Conversation()
    {
    }

    /// <summary>Təsadüfi nömrə: onu bilən söhbəti davam etdirə bilir.</summary>
    public Guid Id { get; private set; }

    public DateTimeOffset StartedAt { get; private set; }

    /// <summary>Gündəlik həddi saymaq üçün.</summary>
    public string? Address { get; private set; }

    /// <summary>Köməkçiyə çəkilən xərc, dollarla.</summary>
    public decimal Cost { get; private set; }

    public IReadOnlyList<ChatMessage> Messages => _messages;

    public static Conversation Start(string? address, DateTimeOffset now) =>
        new() { Id = Guid.NewGuid(), StartedAt = now, Address = address };

    /// <summary>Gözə görünməyən simvolları silir: onlarla mətnin içində gizli əmr göndərmək olur.</summary>
    public static string Clean(string? text) => string.Concat((text ?? string.Empty).EnumerateRunes()
        .Where(rune => rune.Value == '\n' || Rune.GetUnicodeCategory(rune) is not (
            UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned))
        .Select(rune => rune.ToString())).Trim();

    public void Ask(string text, DateTimeOffset now)
    {
        text = Clean(text);

        if (text.Length is 0 or > MaxTextLength)
        {
            throw new DomainException($"Sual 1-{MaxTextLength} hərf olmalıdır.");
        }

        if (_messages.Count(message => message.IsGuest) >= MaxGuestMessages)
        {
            throw new DomainException("Söhbət çox uzandı.");
        }

        _messages.Add(ChatMessage.Create(Id, isGuest: true, text, now));
    }

    public void Answer(string text, DateTimeOffset now) => _messages.Add(ChatMessage.Create(Id, isGuest: false, text, now));

    public void AddCost(decimal cost)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cost);
        Cost += cost;
    }
}

public sealed class ChatMessage
{
    private ChatMessage() => Text = string.Empty;

    public Guid Id { get; private set; }

    public Guid ConversationId { get; private set; }

    public bool IsGuest { get; private set; }

    public string Text { get; private set; }

    public DateTimeOffset SentAt { get; private set; }

    internal static ChatMessage Create(Guid conversationId, bool isGuest, string text, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        ConversationId = conversationId,
        IsGuest = isGuest,
        Text = text,
        SentAt = now,
    };
}
