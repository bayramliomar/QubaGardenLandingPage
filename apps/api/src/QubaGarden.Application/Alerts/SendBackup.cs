using QubaGarden.Application.Abstractions;

namespace QubaGarden.Application.Alerts;

/// <param name="LastName">Sahibkara çatmış son nüsxə.</param>
/// <param name="SentAt">Nə vaxt çatıb; heç biri çatmayıbsa, gözləmənin başlanğıcı.</param>
/// <param name="IsOverdue">Gecikmə artıq bildirilib.</param>
public sealed record BackupState(string? LastName, DateTimeOffset SentAt, bool IsOverdue = false);

/// <summary>Yeni ehtiyat nüsxəni sahibkara göndərir, vaxtında gəlməyəndə xəbər verir.</summary>
/// <remarks>Tək nüsxə yaşayır: uğursuz cəhddən sonra gözləməni yadda saxlayır.</remarks>
public sealed class SendBackup(IBackupFiles files, IBotMessenger messenger, TimeProvider timeProvider)
{
    /// <summary>Nüsxə həftədə bir dəfə çıxır; bir gün ehtiyat.</summary>
    public static readonly TimeSpan OverdueAfter = TimeSpan.FromDays(8);

    public static readonly TimeSpan RetryAfter = TimeSpan.FromMinutes(10);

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
            await SendAsync(file, recipientId, cancellationToken).ConfigureAwait(false);
            _nextTry = DateTimeOffset.MinValue;
            return new BackupState(file.Name, now);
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

    private async Task SendAsync(BackupFile file, long recipientId, CancellationToken cancellationToken)
    {
        if (file.Size > MaxSize)
        {
            await messenger.SendAsync(
                recipientId,
                $"⚠️ Ehtiyat nüsxə hazırdır, amma Telegram üçün böyükdür ({file.Size / 1024 / 1024} MB). O, yalnız serverdə qaldı.",
                cancellationToken).ConfigureAwait(false);
            return;
        }

        var content = files.Open(file);
        await using (content.ConfigureAwait(false))
        {
            await messenger.SendFileAsync(
                recipientId,
                file.Name,
                content,
                "💾 Həftəlik ehtiyat nüsxə. Fayl kilidlidir, yalnız sizdəki açarla açılır. Bu mesajı silməyin.",
                cancellationToken).ConfigureAwait(false);
        }
    }
}
