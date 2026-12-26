namespace QubaGarden.Infrastructure.Chat;

/// <summary><c>Chat</c> bölməsi. Açar yoxdursa, söhbət saytda görünmür.</summary>
public sealed class ChatOptions
{
    public const string Section = "Chat";

    /// <summary><b>Sirrdir.</b></summary>
    public string ApiKey { get; init; } = string.Empty;

    public string Model { get; init; } = "claude-opus-5-6";

    /// <summary>Son 30 günün xərc həddi, dollarla.</summary>
    public decimal MaxCost { get; init; } = 20;

    public bool IsEnabled => ApiKey.Length > 0;
}
