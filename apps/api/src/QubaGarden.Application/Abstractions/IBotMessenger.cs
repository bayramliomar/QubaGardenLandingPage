namespace QubaGarden.Application.Abstractions;

/// <param name="UpdateId">Növbəti sorğuda <c>UpdateId + 1</c> verilir — mesaj təkrar gəlmir.</param>
/// <param name="ButtonId">Mesajın altındakı düymə basılıb; <c>Text</c> onun əmridir, <c>SentAt</c> isə düyməli mesajın vaxtı.</param>
public sealed record IncomingMessage(
    long UpdateId, long SenderId, bool IsPrivate, string Text, DateTimeOffset SentAt, string? ButtonId = null);

/// <param name="Name"><c>/</c> işarəsi olmadan: <c>stats</c>.</param>
public sealed record BotCommand(string Name, string Description);

/// <summary>Mesajın altındakı düymə.</summary>
public abstract record BotButton(string Text);

/// <summary>Basanda <paramref name="Address"/> açılır.</summary>
public sealed record LinkButton(string Text, Uri Address) : BotButton(Text);

/// <summary>Basanda bot <paramref name="Command"/> əmrini alır. Əmr ən çoxu 64 baytdır.</summary>
public sealed record ActionButton(string Text, string Command) : BotButton(Text);

public sealed record BotMessage(string Text, IReadOnlyList<BotButton> Buttons)
{
    public BotMessage(string text) : this(text, [])
    {
    }
}

/// <summary>Bot mesajlaşması.</summary>
public interface IBotMessenger
{
    Task<string> GetUsernameAsync(CancellationToken cancellationToken);

    /// <summary>Yeni mesaj gələnə və ya <paramref name="wait"/> bitənə qədər gözləyir.</summary>
    Task<IReadOnlyList<IncomingMessage>> ReceiveAsync(long offset, TimeSpan wait, CancellationToken cancellationToken);

    /// <summary>Mesajın nömrəsini qaytarır.</summary>
    Task<long> SendAsync(long recipientId, string text, CancellationToken cancellationToken);

    /// <summary>Altında düymələri olan mesaj, hər sətirdə bir düymə. Mesajın nömrəsini qaytarır.</summary>
    Task<long> SendAsync(long recipientId, string text, IReadOnlyList<BotButton> buttons, CancellationToken cancellationToken);

    /// <summary>Yazı xanasının altında həmişə qalan düymələri də göstərir. Basanda onun yazısı mesaj kimi gəlir.</summary>
    Task<long> SendMenuAsync(long recipientId, string text, IReadOnlyList<string> labels, CancellationToken cancellationToken);

    /// <summary>Basılan düymənin üstündəki gözləmə işarəsini götürür.</summary>
    Task AcknowledgeAsync(string buttonId, CancellationToken cancellationToken);

    /// <summary>Fayl göndərir, telefonda səs çıxarmadan. Mesajın nömrəsini qaytarır.</summary>
    Task<long> SendFileAsync(long recipientId, string name, Stream content, string caption, CancellationToken cancellationToken);

    /// <summary>Əvvəl göndərilmiş mesajdakı faylı yenisi ilə əvəz edir. Mesaj artıq yoxdursa <c>false</c>.</summary>
    Task<bool> ReplaceFileAsync(
        long recipientId, long messageId, string name, Stream content, string caption, CancellationToken cancellationToken);

    Task DeleteAsync(long recipientId, long messageId, CancellationToken cancellationToken);

    /// <summary>Yazı xanasının yanındakı "Menu" siyahısı. Yalnız <paramref name="recipientId"/> görür.</summary>
    Task SetCommandsAsync(long recipientId, IReadOnlyList<BotCommand> commands, CancellationToken cancellationToken);
}

/// <summary>Mesajlaşma xidməti cavab vermədi. Mətndə ünvan yoxdur: bot açarı ünvanın içindədir.</summary>
public sealed class BotMessengerException : Exception
{
    public BotMessengerException()
    {
    }

    /// <summary>Xidmət işləyir, amma sorğunu qəbul etmədi: təkrar etmək kömək etmir.</summary>
    public bool IsRejected { get; init; }

    public BotMessengerException(string message) : base(message)
    {
    }

    public BotMessengerException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
