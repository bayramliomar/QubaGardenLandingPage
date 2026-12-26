using QubaGarden.Domain.Common;

namespace QubaGarden.Domain.Chat;

/// <summary>Sahibkarın köməkçi üçün yazdığı qaydalar: giriş saatı, ləğv etmə, ev heyvanı. Bazada tək sətirdir.</summary>
public sealed class AssistantNotes
{
    public const int SingleId = 1;

    public const int MaxLength = 8000;

    private AssistantNotes() => Text = string.Empty;

    public int Id { get; private set; }

    public string Text { get; private set; }

    /// <summary>Hər dəyişiklikdə artır: köhnə səhifə yenisinin üstünə yaza bilmir.</summary>
    public int Version { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static AssistantNotes Create(string text, DateTimeOffset createdAt) =>
        new() { Id = SingleId, Text = text, Version = 1, UpdatedAt = createdAt };

    public void Replace(string text, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(text);
        text = text.Trim();

        if (text.Length > MaxLength)
        {
            throw new DomainException($"Mətn ən çox {MaxLength} hərf ola bilər.");
        }

        Text = text;
        Version++;
        UpdatedAt = now;
    }
}
