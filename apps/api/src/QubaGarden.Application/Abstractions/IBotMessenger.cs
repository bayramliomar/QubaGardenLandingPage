namespace QubaGarden.Application.Abstractions;

/// <param name="UpdateId">Növbəti sorğuda <c>UpdateId + 1</c> verilir — mesaj təkrar gəlmir.</param>
public sealed record IncomingMessage(long UpdateId, long SenderId, bool IsPrivate, string Text, DateTimeOffset SentAt);

/// <param name="Name"><c>/</c> işarəsi olmadan: <c>stats</c>.</param>
public sealed record BotCommand(string Name, string Description);

/// <summary>Mesajın altındakı düymə: basanda <paramref name="Address"/> açılır.</summary>
public sealed record LinkButton(string Text, Uri Address);

/// <summary>Bot mesajlaşması.</summary>
public interface IBotMessenger
{
    Task<string> GetUsernameAsync(CancellationToken cancellationToken);

    /// <summary>Yeni mesaj gələnə və ya <paramref name="wait"/> bitənə qədər gözləyir.</summary>
    Task<IReadOnlyList<IncomingMessage>> ReceiveAsync(long offset, TimeSpan wait, CancellationToken cancellationToken);

    /// <summary>Mesajın nömrəsini qaytarır.</summary>
    Task<long> SendAsync(long recipientId, string text, CancellationToken cancellationToken);

    /// <summary>Altında link düymələri olan mesaj, hər sətirdə bir düymə. Mesajın nömrəsini qaytarır.</summary>
    Task<long> SendAsync(long recipientId, string text, IReadOnlyList<LinkButton> buttons, CancellationToken cancellationToken);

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
