using System.Globalization;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Admin;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Alerts;

/// <summary>Nə bildirilib. Yenidən başlayanda itməsin deyə saxlanılır.</summary>
/// <param name="CheckedUntil">Bu ana qədər olan hadisələr artıq bildirilib.</param>
/// <param name="StaleFeeds">Oxunmadığı artıq bildirilmiş təqvimlər.</param>
/// <param name="ReportedUntil">Bu günə qədər olan statistika özətləri göndərilib.</param>
/// <param name="Backup">Ehtiyat nüsxənin göndərilməsi.</param>
/// <param name="RemindedUntil">Bu ana qədər dolan günlər üçün platformaları yeniləmək xatırladılıb.</param>
/// <param name="BookingsToldUntil">Bu ana qədər olan rezervasiya istəkləri bildirilib.</param>
/// <param name="MenuVersion">Yazı xanasının altındakı düymələrin göstərilmiş siyahısı.</param>
public sealed record AlertState(
    DateTimeOffset CheckedUntil, IReadOnlyList<string> StaleFeeds, DateOnly? ReportedUntil = null, BackupState? Backup = null,
    DateTimeOffset? RemindedUntil = null, DateTimeOffset? BookingsToldUntil = null,
    int MenuVersion = 0);

/// <summary>Bazaya görə nəyin bildirilməli olduğunu tapır. Göndərmir.</summary>
public sealed class FindAlerts(IAlertSource source, TimeProvider timeProvider)
{
    public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(30);

    /// <summary>Hadisənin vaxtı bazaya yazılmadan əvvəl qoyulur — son saniyələr növbəti yoxlamaya qalır.</summary>
    internal static readonly TimeSpan CommitDelay = TimeSpan.FromSeconds(5);

    private static readonly Dictionary<string, string> Events = new(StringComparer.Ordinal)
    {
        ["admin.signed_in"] = "🔑 Panelə giriş oldu.",
        ["admin.sign_in_locked"] = "⚠️ Panelin şifrəsi və ya kodu 5 dəfə səhv yazıldı. Giriş 15 dəqiqəlik bağlandı.",
        [AddressGuard.Blocked] = "⛔ 3 səhv cəhd oldu. Panel bu internet ünvanına həmişəlik bağlandı.",
        [AddressGuard.Unblocked] = "⚠️ İnternet ünvanı blokdan çıxarıldı.",
        ["admin.setup_link_created"] = "⚠️ Panel üçün yeni şifrə qurmaq linki yaradıldı.",
        ["admin.setup_completed"] = "⚠️ Panelin şifrəsi və Google Authenticator kodu yenidən quruldu.",
        ["admin.locked"] = "🔒 Panelə bütün girişlər bağlandı.",
    };

    /// <summary>İlk işə düşmə: köhnə hadisələr bildirilmir.</summary>
    public AlertState Start() => new(timeProvider.GetUtcNow() - CommitDelay, []);

    public async Task<(IReadOnlyList<BotMessage> Messages, AlertState State)> ExecuteAsync(
        AlertState state, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(state);

        var now = timeProvider.GetUtcNow();
        var until = now - CommitDelay;

        var events = await source.GetEventsAsync([.. Events.Keys, .. BlockNews.Actions], state.CheckedUntil, until, cancellationToken).ConfigureAwait(false);
        var feeds = await source.GetFeedsAsync(cancellationToken).ConfigureAwait(false);

        var names = feeds.ToDictionary(Key, Name);
        var stale = feeds.Where(feed => IsStale(feed, now)).Select(Key).ToList();
        var newlyStale = stale.Except(state.StaleFeeds).ToList();
        var recovered = state.StaleFeeds.Except(stale).Where(names.ContainsKey).ToList();

        var messages = events.Where(entry => Events.ContainsKey(entry.Action)).Select(Describe).ToList();

        if (BlockNews.Describe(events.Where(entry => BlockNews.Actions.Contains(entry.Action)), BakuTime.DayOf(now)) is { } news)
        {
            messages.Add(new BotMessage(news));
        }

        if (newlyStale.Count > 0)
        {
            messages.Add(new BotMessage(
                $"⚠️ {StaleAfter.TotalMinutes:0} dəqiqədir bu təqvimlər oxunmur:\n{List(newlyStale)}\n"
                + "Oradan gələn yeni rezervasiyalar görünmür."));
        }

        if (recovered.Count > 0)
        {
            messages.Add(new BotMessage($"✅ Bu təqvimlər yenidən oxunur:\n{List(recovered)}"));
        }

        return (messages, state with { CheckedUntil = until > state.CheckedUntil ? until : state.CheckedUntil, StaleFeeds = stale });

        string List(IEnumerable<string> keys) => string.Join('\n', keys.Select(key => $"• {names[key]}"));
    }

    /// <summary><c>/status</c> üçün: hər təqvimin son oxunması.</summary>
    public async Task<string> DescribeFeedsAsync(CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var feeds = await source.GetFeedsAsync(cancellationToken).ConfigureAwait(false);

        return string.Join('\n', feeds.Select(feed =>
            $"{(IsStale(feed, now) ? "⚠️" : "✅")} {Name(feed)}: {(feed.LastSyncedAt is { } at ? BakuTime.Format(at) : "heç vaxt")}"));
    }

    /// <summary>Heç oxunmamış təqvim də köhnə sayılır.</summary>
    private static bool IsStale(FeedStatus feed, DateTimeOffset now) => !(now - feed.LastSyncedAt <= StaleAfter);

    private static BotMessage Describe(AuditEntry entry)
    {
        var text = $"{Events[entry.Action]}\n{BakuTime.Format(entry.OccurredAt)}{(entry.Details.Length > 0 ? $"\n{entry.Details}" : string.Empty)}";

        return entry.Action == AddressGuard.Blocked
            ? new BotMessage($"{text}\n\nBu siz idinizsə, bloku açın.", [AddressGuard.ButtonFor(AddressGuard.AddressOf(entry.Details))])
            : new BotMessage(text);
    }

    private static string Key(FeedStatus feed) => $"{feed.Channel}/{feed.Unit}";

    private static string Name(FeedStatus feed) => $"{NameOf(feed.Channel)}, {NameOf(feed.Unit)}";

    internal static string NameOf(Channel channel) => channel switch
    {
        Channel.Booking => "Booking.com",
        Channel.Vrbo => "VRBO",
        _ => channel.ToString(),
    };

    internal static string NameOf(UnitId unit) => unit switch
    {
        UnitId.Floor1 => "1-ci mərtəbə",
        UnitId.Floor2 => "2-ci mərtəbə",
        _ => "Bütün ev",
    };
}

/// <summary>Bakı vaxtı: yay saatı yoxdur, fərq sabitdir.</summary>
public static class BakuTime
{
    private static readonly TimeSpan Offset = TimeSpan.FromHours(4);

    public static DateOnly DayOf(DateTimeOffset time) => DateOnly.FromDateTime(time.ToOffset(Offset).DateTime);

    /// <summary>Günün başlanğıcı, bazanın qəbul etdiyi kimi — UTC-də.</summary>
    public static DateTimeOffset StartOf(DateOnly day) => new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), Offset).ToUniversalTime();

    public static TimeOnly TimeOf(DateTimeOffset time) => TimeOnly.FromDateTime(time.ToOffset(Offset).DateTime);

    public static string Format(DateTimeOffset time) =>
        time.ToOffset(Offset).ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
}
