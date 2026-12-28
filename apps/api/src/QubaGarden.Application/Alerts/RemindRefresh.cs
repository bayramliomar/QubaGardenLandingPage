using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Channels;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Alerts;

/// <summary>Platformada bizim təqvimi dərhal oxudan səhifə.</summary>
/// <param name="Units">Bu səhifənin yenilədiyi mərtəbələr.</param>
public sealed record RefreshPage(Channel Channel, IReadOnlyList<UnitId> Units, Uri Address);

public sealed record RefreshReminder(string Text, IReadOnlyList<LinkButton> Buttons);

/// <summary>
/// Gün dolanda digər platformaları yeniləməyi xatırladır: özləri təqvimi 3 saata qədər gec oxuyur (ADR-0019).
/// Platformanın düyməsini basmır, yalnız səhifəsini açan link verir.
/// </summary>
public sealed class RemindRefresh(IAlertSource source, IReadOnlyList<RefreshPage> pages, TimeProvider timeProvider)
{
    private const int MaxListed = 10;

    /// <param name="remindedUntil"><c>null</c> — ilk işə düşmə: köhnə günlər xatırladılmır.</param>
    /// <returns>Xatırladılası gün yoxdursa <c>Reminder</c> <c>null</c>-dur.</returns>
    public async Task<(RefreshReminder? Reminder, DateTimeOffset RemindedUntil)> ExecuteAsync(
        DateTimeOffset? remindedUntil, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var until = now - FindAlerts.CommitDelay;

        if (remindedUntil is not { } since || since >= until)
        {
            return (null, remindedUntil ?? until);
        }

        var events = await source.GetEventsAsync(BlockNews.Actions, since - ChangeHold.Delay, until, cancellationToken).ConfigureAwait(false);
        var filled = BlockNews.FindFilled(events, BakuTime.DayOf(now))
            .Where(change => PublishedAt(change) is var at && at > since && at <= until)
            .ToList();
        var toRefresh = pages.Where(page => filled.Exists(change => IsBehind(page, change))).ToList();

        return (toRefresh.Count == 0 ? null : Describe(filled, toRefresh), until);
    }

    /// <summary>Paneldəki dəyişiklik gözləmədən sonra çıxır: ondan əvvəl yenilənən platforma köhnə təqvimi oxuyardı.</summary>
    private static DateTimeOffset PublishedAt(BlockNews.Change change) =>
        change.Channel is null ? change.At + ChangeHold.Delay : change.At;

    /// <summary>Rezervasiyanın gəldiyi platforma günü onsuz da bilir.</summary>
    private static bool IsBehind(RefreshPage page, BlockNews.Change change) =>
        page.Channel != change.Channel && (change.Unit == UnitId.WholeHouse || page.Units.Contains(change.Unit));

    private static RefreshReminder Describe(List<BlockNews.Change> filled, List<RefreshPage> toRefresh)
    {
        var days = string.Join('\n', filled.Take(MaxListed).Select(change => $"• {change.Place}\n  {BlockNews.Format(change.Days)}"))
            + (filled.Count > MaxListed ? $"\nVə daha {filled.Count - MaxListed}." : string.Empty);
        var steps = string.Join('\n', toRefresh.Select(page => page.Channel).Distinct().Select(channel => $"• {FindAlerts.NameOf(channel)}: {StepsOf(channel)}"));

        return new RefreshReminder(
            $"🔄 Platformaları yeniləyin. Yeniləməsəniz, bu günlər orada 3 saata qədər satışda qala bilər:\n{days}\n\n"
            + $"Düymə səhifəni açır. Orada bunu basın:\n{steps}",
            [.. toRefresh.Select(page => new LinkButton(LabelOf(page), page.Address))]);
    }

    private static string LabelOf(RefreshPage page) =>
        page.Units is [var only] ? $"{FindAlerts.NameOf(page.Channel)}, {FindAlerts.NameOf(only)}" : FindAlerts.NameOf(page.Channel);

    /// <summary>Yol tam yazılır: telefonda link platformanın öz tətbiqini və ya giriş səhifəsini aça bilər.</summary>
    private static string StepsOf(Channel channel) => channel switch
    {
        Channel.Airbnb => "Calendar → Availability → ən aşağıda \"Quba Garden\" → Refresh",
        Channel.Booking => "Rates & availability → Sync calendars → mərtəbənin altında Refresh connection",
        _ => "Calendar → Settings → Availability → Connect calendars → yuxarı sağdakı dairəvi ox",
    };
}
