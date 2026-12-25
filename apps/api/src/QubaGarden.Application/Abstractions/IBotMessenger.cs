namespace QubaGarden.Application.Abstractions;

/// <param name="UpdateId">Növbəti sorğuda <c>UpdateId + 1</c> verilir — mesaj təkrar gəlmir.</param>
public sealed record IncomingMessage(long UpdateId, long SenderId, bool IsPrivate, string Text, DateTimeOffset SentAt);

/// <param name="Name"><c>/</c> işarəsi olmadan: <c>stats</c>.</param>
public sealed record BotCommand(string Name, string Description);

/// <summary>Bot mesajlaşması.</summary>
public interface IBotMessenger
{
    Task<string> GetUsernameAsync(CancellationToken cancellationToken);

    /// <summary>Yeni mesaj gələnə və ya <paramref name="wait"/> bitənə qədər gözləyir.</summary>
    Task<IReadOnlyList<IncomingMessage>> ReceiveAsync(long offset, TimeSpan wait, CancellationToken cancellationToken);

    /// <summary>Mesajın nömrəsini qaytarır.</summary>
    Task<long> SendAsync(long recipientId, string text, CancellationToken cancellationToken);

    /// <summary>Fayl göndərir, telefonda səs çıxarmadan.</summary>
    Task SendFileAsync(long recipientId, string name, Stream content, string caption, CancellationToken cancellationToken);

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

    public BotMessengerException(string message) : base(message)
    {
    }

    public BotMessengerException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
