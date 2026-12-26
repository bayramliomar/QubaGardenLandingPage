using QubaGarden.Application.Abstractions;

namespace QubaGarden.Application.Alerts;

/// <param name="LastName">Sahibkara çatmış son nüsxə.</param>
/// <param name="SentAt">Nə vaxt çatıb; heç biri çatmayıbsa, gözləmənin başlanğıcı.</param>
/// <param name="IsOverdue">Gecikmə artıq bildirilib.</param>
/// <param name="Messages">Nüsxə olan mesajlar, köhnədən yeniyə.</param>
public sealed record BackupState(
    string? LastName, DateTimeOffset SentAt, bool IsOverdue = false, IReadOnlyList<long>? Messages = null);

/// <summary>Yeni ehtiyat nüsxəni sahibkara göndərir, vaxtında gəlməyəndə xəbər verir.</summary>
/// <remarks>Tək nüsxə yaşayır: uğursuz cəhddən sonra gözləməni yadda saxlayır.</remarks>
public sealed class SendBackup(IBackupFiles files, IBotMessenger messenger, TimeProvider timeProvider)
{
    /// <summary>Nüsxə həftədə bir dəfə çıxır; bir gün ehtiyat.</summary>
    public static readonly TimeSpan OverdueAfter = TimeSpan.FromDays(8);

    public static readonly TimeSpan RetryAfter = TimeSpan.FromMinutes(10);

    /// <summary>Söhbətdə qalan nüsxələr. Serverdə də bu qədərdir (<c>backup.sh</c>).</summary>
    public const int Keep = 3;

    /// <summary>Telegram botdan 50 MB-dan böyük fayl qəbul etmir.</summary>
    public const long MaxSize = 49L * 1024 * 1024;

    private DateTimeOffset _nextTry = DateTimeOffset.MinValue;

    public async Task<BackupState> ExecuteAsync(BackupState? state, long recipientId, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        state ??= new BackupState(null, now);

        if (now >= _nextTry && files.GetLatest() is { } file && file.Name != state.LastName)
        {
            _nextTry = now + RetryAfter;
            var messages = await SendAsync(file, state.Messages ?? [], now, recipientId, cancellationToken).ConfigureAwait(false);
            _nextTry = DateTimeOffset.MinValue;
            return new BackupState(file.Name, now, Messages: messages);
        }

        if (!state.IsOverdue && now - state.SentAt > OverdueAfter)
        {
            await messenger.SendAsync(
                recipientId,
                $"⚠️ {OverdueAfter.TotalDays:0} gündür yeni ehtiyat nüsxə gəlmir. Sayt və təqvim işləyir, amma nüsxə köhnəlir.",
                cancellationToken).ConfigureAwait(false);
            return state with { IsOverdue = true };
        }

        return state;
    }

    /// <remarks>
    /// Telegram 48 saatdan köhnə mesajı sildirmir, amma dəyişdirir — ona görə yeni nüsxə ən köhnəsinin yerinə yazılır.
    /// </remarks>
    private async Task<IReadOnlyList<long>> SendAsync(
        BackupFile file, IReadOnlyList<long> messages, DateTimeOffset now, long recipientId, CancellationToken cancellationToken)
    {
        if (file.Size > MaxSize)
        {
            await messenger.SendAsync(
                recipientId,
                $"⚠️ Ehtiyat nüsxə hazırdır, amma Telegram üçün böyükdür ({file.Size / 1024 / 1024} MB). O, yalnız serverdə qaldı.",
                cancellationToken).ConfigureAwait(false);
            return messages;
        }

        var caption = $"💾 Ehtiyat nüsxə, {BakuTime.Format(now)}\nFayl kilidlidir, yalnız sizdəki açarla açılır. "
            + $"Son {Keep} nüsxə qalır, köhnəsini bot özü əvəz edir.";

        if (messages.Count >= Keep)
        {
            var replacement = files.Open(file);
            await using (replacement.ConfigureAwait(false))
            {
                if (await messenger.ReplaceFileAsync(recipientId, messages[0], file.Name, replacement, caption, cancellationToken)
                    .ConfigureAwait(false))
                {
                    return [.. messages.Skip(1), messages[0]];
                }
            }

            // Sahibkar həmin mesajı özü silib.
            messages = [.. messages.Skip(1)];
        }

        var content = files.Open(file);
        await using (content.ConfigureAwait(false))
        {
            return
            [
                .. messages,
                await messenger.SendFileAsync(recipientId, file.Name, content, caption, cancellationToken).ConfigureAwait(false),
            ];
        }
    }
}
