using System.Text;
using QubaGarden.Application.Abstractions;

namespace QubaGarden.Application.Alerts;

/// <summary>Proqram xətaları və dayanmış xidmətlər. Bazaya ehtiyacı yoxdur — baza sönəndə də işləyir.</summary>
/// <remarks>Tək nüsxə yaşayır: eyni xətanı hər dövrədə təkrar bildirməmək üçün yadda saxlayır.</remarks>
public sealed class ServiceAlerts(IErrorReports errors, IServiceProbe probe, TimeProvider timeProvider)
{
    /// <summary>Eyni xəta bu müddətdə bir dəfə bildirilir.</summary>
    public static readonly TimeSpan RepeatAfter = TimeSpan.FromHours(1);

    private const int MaxPerCheck = 5;

    private readonly Dictionary<string, DateTimeOffset> _reported = new(StringComparer.Ordinal);

    private readonly HashSet<string> _down = new(StringComparer.Ordinal);

    /// <summary><paramref name="sendAsync"/> uğursuz olsa, həmin xəbər növbəti yoxlamada yenidən göndərilir.</summary>
    public async Task ExecuteAsync(Func<string, Task> sendAsync, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sendAsync);

        await ReportErrorsAsync(sendAsync, cancellationToken).ConfigureAwait(false);

        foreach (var (name, isUp) in await probe.CheckAsync(cancellationToken).ConfigureAwait(false))
        {
            if (!isUp && !_down.Contains(name))
            {
                await sendAsync($"🛑 {Name(name)} dayanıb, cavab vermir.").ConfigureAwait(false);
                _down.Add(name);
            }
            else if (isUp && _down.Contains(name))
            {
                await sendAsync($"✅ {Name(name)} yenidən işləyir.").ConfigureAwait(false);
                _down.Remove(name);
            }
        }
    }

    /// <summary><c>/status</c> üçün.</summary>
    public async Task<string> DescribeServicesAsync(CancellationToken cancellationToken = default)
    {
        var services = await probe.CheckAsync(cancellationToken).ConfigureAwait(false);
        var features = await probe.GetFeaturesAsync(cancellationToken).ConfigureAwait(false);

        return string.Join('\n',
        [
            .. services.Select(service => $"{(service.Value ? "✅" : "🛑")} {Name(service.Key)}"),
            .. features.Select(feature => feature.Value switch
            {
                true => $"✅ {Name(feature.Key)}: açıqdır",
                false => $"⏸ {Name(feature.Key)}: bağlıdır",
                null => $"🛑 {Name(feature.Key)}: cavab vermir",
            }),
        ]);
    }

    private async Task ReportErrorsAsync(Func<string, Task> sendAsync, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        foreach (var old in _reported.Where(entry => now - entry.Value >= RepeatAfter).Select(entry => entry.Key).ToList())
        {
            _reported.Remove(old);
        }

        var sent = 0;
        foreach (var group in (await errors.GetPendingAsync(cancellationToken).ConfigureAwait(false)).GroupBy(KeyOf))
        {
            if (!_reported.ContainsKey(group.Key))
            {
                if (sent++ == MaxPerCheck)
                {
                    // Qalanları növbəti yoxlamada.
                    return;
                }

                var first = group.First();
                var count = group.Count() > 1 ? $" ({group.Count()} dəfə)" : string.Empty;
                await sendAsync($"❗ Xəta{count}: {Name(first.Service)}\n{BakuTime.Format(first.OccurredAt)}\n\n{first.Text}")
                    .ConfigureAwait(false);
                _reported[group.Key] = now;
            }

            errors.Remove(group);
        }
    }

    /// <summary>Rəqəmlər sayılmır: "3 dövrədir oxunmur" və "4 dövrədir oxunmur" eyni xətadır.</summary>
    private static string KeyOf(ErrorReport report)
    {
        var key = new StringBuilder(report.Service).Append(':');
        foreach (var letter in report.Text.Where(letter => !char.IsAsciiDigit(letter)))
        {
            key.Append(letter);
        }

        return key.ToString();
    }

    private static string Name(string service) => service switch
    {
        "worker" => "Təqvim oxuyan proqram",
        "api" => "Təqvim linkləri və sayt məzmunu",
        "admin" => "İdarə paneli",
        "bot" => "Telegram botu",
        "chat" => "Saytdakı söhbət (Qubi)",
        "offer" => "Əməkdaşlıq təklifinin maillə göndərilməsi",
        _ => service,
    };
}
