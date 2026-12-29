using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using QubaGarden.Application.Abstractions;

namespace QubaGarden.Infrastructure.Telegram;

/// <summary>Telegram Bot API. Yalnız <c>api.telegram.org</c>-a qoşulur; kənardan heç nə qəbul etmir (webhook yoxdur).</summary>
/// <remarks><b>Bot açarı ünvanın içindədir</b>, ona görə ünvan heç bir log-a və istisnaya düşmür.</remarks>
internal sealed class TelegramMessenger(HttpClient http, IConfiguration configuration) : IBotMessenger
{
    public const string TokenSetting = "Telegram:Token";

    private static readonly string[] MessagesAndButtons = ["message", "callback_query"];

    private const int ButtonsInRow = 2;

    private readonly string _baseUrl = configuration[TokenSetting] is { Length: > 0 } token
        ? $"https://api.telegram.org/bot{token}/"
        : throw new InvalidOperationException($"{TokenSetting} təyin edilməyib.");

    public async Task<string> GetUsernameAsync(CancellationToken cancellationToken) =>
        (await CallAsync("getMe", new { }, cancellationToken).ConfigureAwait(false)).GetProperty("username").GetString()!;

    public async Task<IReadOnlyList<IncomingMessage>> ReceiveAsync(long offset, TimeSpan wait, CancellationToken cancellationToken)
    {
        var updates = await CallAsync(
            "getUpdates",
            new { offset, timeout = (int)wait.TotalSeconds, allowed_updates = MessagesAndButtons },
            cancellationToken).ConfigureAwait(false);

        return [.. updates.EnumerateArray().Select(Parse)];
    }

    public async Task<long> SendAsync(long recipientId, string text, CancellationToken cancellationToken)
    {
        var message = await CallAsync(
            "sendMessage",
            // Önizləmə söndürülüb: əks halda Telegram-ın serveri linki özü açardı.
            new { chat_id = recipientId, text, link_preview_options = new { is_disabled = true } },
            cancellationToken).ConfigureAwait(false);

        return message.GetProperty("message_id").GetInt64();
    }

    public async Task<long> SendAsync(
        long recipientId, string text, IReadOnlyList<BotButton> buttons, CancellationToken cancellationToken)
    {
        var message = await CallAsync(
            "sendMessage",
            new
            {
                chat_id = recipientId,
                text,
                link_preview_options = new { is_disabled = true },
                reply_markup = new { inline_keyboard = buttons.Select(button => new[] { Describe(button) }) },
            },
            cancellationToken).ConfigureAwait(false);

        return message.GetProperty("message_id").GetInt64();
    }

    public async Task<long> SendMenuAsync(
        long recipientId, string text, IReadOnlyList<string> labels, CancellationToken cancellationToken)
    {
        var message = await CallAsync(
            "sendMessage",
            new
            {
                chat_id = recipientId,
                text,
                link_preview_options = new { is_disabled = true },
                reply_markup = new
                {
                    keyboard = labels.Select(label => new { text = label }).Chunk(ButtonsInRow),
                    is_persistent = true,
                    resize_keyboard = true,
                },
            },
            cancellationToken).ConfigureAwait(false);

        return message.GetProperty("message_id").GetInt64();
    }

    public Task AcknowledgeAsync(string buttonId, CancellationToken cancellationToken) =>
        CallAsync("answerCallbackQuery", new { callback_query_id = buttonId }, cancellationToken);

    private static Dictionary<string, string> Describe(BotButton button) => button switch
    {
        LinkButton link => new() { ["text"] = link.Text, ["url"] = link.Address.AbsoluteUri },
        ActionButton action => new() { ["text"] = action.Text, ["callback_data"] = action.Command },
        _ => throw new ArgumentOutOfRangeException(nameof(button)),
    };

    public async Task<long> SendFileAsync(
        long recipientId, string name, Stream content, string caption, CancellationToken cancellationToken)
    {
        using var form = new MultipartFormDataContent
        {
            { new StringContent(recipientId.ToString(CultureInfo.InvariantCulture)), "chat_id" },
            { new StringContent(caption), "caption" },
            { new StringContent("true"), "disable_notification" },
            { new StreamContent(content), "document", name },
        };
        return (await PostAsync("sendDocument", form, cancellationToken).ConfigureAwait(false)).GetProperty("message_id").GetInt64();
    }

    public async Task<bool> ReplaceFileAsync(
        long recipientId, long messageId, string name, Stream content, string caption, CancellationToken cancellationToken)
    {
        using var form = new MultipartFormDataContent
        {
            { new StringContent(recipientId.ToString(CultureInfo.InvariantCulture)), "chat_id" },
            { new StringContent(messageId.ToString(CultureInfo.InvariantCulture)), "message_id" },
            { JsonContent.Create(new { type = "document", media = "attach://document", caption }), "media" },
            { new StreamContent(content), "document", name },
        };

        try
        {
            await PostAsync("editMessageMedia", form, cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (BotMessengerException error) when (error.IsRejected)
        {
            return false;
        }
    }

    public Task DeleteAsync(long recipientId, long messageId, CancellationToken cancellationToken) =>
        CallAsync("deleteMessage", new { chat_id = recipientId, message_id = messageId }, cancellationToken);

    public Task SetCommandsAsync(long recipientId, IReadOnlyList<BotCommand> commands, CancellationToken cancellationToken) =>
        CallAsync(
            "setMyCommands",
            new
            {
                commands = commands.Select(command => new { command = command.Name, description = command.Description }),
                scope = new { type = "chat", chat_id = recipientId },
            },
            cancellationToken);

    /// <summary>Mətn olmayan yeniləmə də qaytarılır — nömrəsi təsdiqlənməsə, təkrar gələrdi.</summary>
    private static IncomingMessage Parse(JsonElement update)
    {
        var id = update.GetProperty("update_id").GetInt64();

        if (update.TryGetProperty("callback_query", out var press) && press.TryGetProperty("message", out var under))
        {
            return new IncomingMessage(
                id,
                press.GetProperty("from").GetProperty("id").GetInt64(),
                under.GetProperty("chat").GetProperty("type").GetString() == "private",
                press.TryGetProperty("data", out var data) ? data.GetString()! : string.Empty,
                DateTimeOffset.FromUnixTimeSeconds(under.GetProperty("date").GetInt64()),
                press.GetProperty("id").GetString());
        }

        if (!update.TryGetProperty("message", out var message) || !message.TryGetProperty("from", out var sender))
        {
            return new IncomingMessage(id, 0, IsPrivate: false, string.Empty, DateTimeOffset.UnixEpoch);
        }

        return new IncomingMessage(
            id,
            sender.GetProperty("id").GetInt64(),
            message.GetProperty("chat").GetProperty("type").GetString() == "private",
            message.TryGetProperty("text", out var text) ? text.GetString()! : string.Empty,
            DateTimeOffset.FromUnixTimeSeconds(message.GetProperty("date").GetInt64()));
    }

    private async Task<JsonElement> CallAsync(string method, object body, CancellationToken cancellationToken)
    {
        using var content = JsonContent.Create(body);
        return await PostAsync(method, content, cancellationToken).ConfigureAwait(false);
    }

    private async Task<JsonElement> PostAsync(string method, HttpContent content, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.PostAsync(new Uri(_baseUrl + method), content, cancellationToken).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                throw new BotMessengerException($"Telegram {method}: HTTP {(int)response.StatusCode}")
                {
                    IsRejected = response.StatusCode == HttpStatusCode.BadRequest,
                };
            }

            return (await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken).ConfigureAwait(false)).GetProperty("result");
        }
        catch (HttpRequestException error)
        {
            throw new BotMessengerException($"Telegram {method}: {error.HttpRequestError}");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new BotMessengerException($"Telegram {method}: vaxt bitdi");
        }
    }
}
