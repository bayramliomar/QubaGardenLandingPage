using System.Globalization;
using System.Text.RegularExpressions;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Alerts;
using QubaGarden.Application.Availability;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Bookings;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Application.Bookings;

/// <summary>Sahibkarın Telegram-dakı qərarları, rezervasiya siyahısı və gəlir.</summary>
public sealed partial class ManageBookings(IBookingStore bookings, IDiscountStore discounts, IBlockReader blocks, IPlatformClosureReader closures, TimeProvider timeProvider)
{
    /// <summary>Tarixçədə və blokda. Botun bazadakı icazəsi yalnız bu adladır.</summary>
    public const string Actor = "telegram";

    private const int MaxListed = 20;

    public static ActionButton ConfirmButton(Booking booking) => new($"✅ Beh gəldi, №{booking.Number} təsdiqlə", $"/beh_{booking.Number}");

    public static IReadOnlyList<ActionButton> AnswerButtons(DiscountRequest request) =>
        [new($"✅ Hə, {request.WantedTotal} AZN olsun", $"/he_{request.Number}"), new($"❌ Yox, {request.Total} AZN qalsın", $"/yox_{request.Number}")];

    public static bool IsDecision(string text) => Decision().IsMatch(text);

    /// <returns><c>null</c> — bu əmr rezervasiyaya aid deyil.</returns>
    public async Task<string?> ExecuteAsync(string command, CancellationToken cancellationToken = default)
    {
        if (Decision().Match(command) is not { Success: true } match
            || !int.TryParse(match.Groups["number"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
        {
            return null;
        }

        return match.Groups["name"].Value switch
        {
            "he" => await AnswerAsync(number, isAccepted: true, cancellationToken).ConfigureAwait(false),
            "yox" => await AnswerAsync(number, isAccepted: false, cancellationToken).ConfigureAwait(false),
            _ => await bookings.InTurnAsync(() => ConfirmAsync(number, cancellationToken), cancellationToken).ConfigureAwait(false),
        };
    }

    /// <summary>Hələ bitməmiş rezervasiyalar, yaxından uzağa.</summary>
    public async Task<string> DescribeListAsync(CancellationToken cancellationToken = default)
    {
        var today = BakuTime.DayOf(timeProvider.GetUtcNow());
        var coming = (await bookings.GetConfirmedAsync(cancellationToken).ConfigureAwait(false))
            .Where(booking => booking.Range.End >= today)
            .OrderBy(booking => booking.Range.Start)
            .ToList();

        return coming.Count == 0
            ? "Qubi ilə gələn rezervasiya yoxdur."
            : $"📒 Rezervasiyalar: {coming.Count}\n\n{string.Join("\n\n", coming.Take(MaxListed).Select(Describe))}"
                + (coming.Count > MaxListed ? $"\n\nVə daha {coming.Count - MaxListed}." : string.Empty);
    }

    /// <summary>Təsdiq edildiyi günə görə: bu gün, bu həftə, bu ay, cəmi.</summary>
    public async Task<string> DescribeIncomeAsync(CancellationToken cancellationToken = default)
    {
        var today = BakuTime.DayOf(timeProvider.GetUtcNow());
        var confirmed = await bookings.GetConfirmedAsync(cancellationToken).ConfigureAwait(false);

        return "💵 Qubi ilə gələn rezervasiyalar, təsdiq etdiyiniz günə görə:\n"
            + $"{Sum("Bu gün", today)}\n{Sum("Bu həftə", NightPrices.MondayOf(today))}\n"
            + $"{Sum("Bu ay", new DateOnly(today.Year, today.Month, 1))}\n{Sum("Cəmi", DateOnly.MinValue)}";

        string Sum(string title, DateOnly since)
        {
            var counted = confirmed.Where(booking => BakuTime.DayOf(booking.ConfirmedAt!.Value) >= since).ToList();
            return $"• {title}: {counted.Sum(booking => booking.Total)} AZN ({counted.Count} rezervasiya)";
        }
    }

    internal static string Describe(Booking booking) =>
        $"№{booking.Number} · {booking.Name}, {booking.Phone}\n"
        + $"{FindAlerts.NameOf(booking.Unit)}, {booking.Guests} qonaq\n"
        + $"{BlockNews.Format(booking.Range)}\n"
        + $"Cəmi {booking.Total} AZN, beh {Booking.Deposit}, qalıq {booking.Total - Booking.Deposit}";

    /// <summary>Vaxtı bitmiş istək də təsdiqlənir, əgər günlər hələ boşdursa: beh gec gələ bilər.</summary>
    private async Task<string> ConfirmAsync(int number, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var booking = await bookings.FindAsync(number, cancellationToken).ConfigureAwait(false);

        if (booking is null)
        {
            return $"№{number} tapılmadı.";
        }

        if (booking.StatusAt(now) == BookingStatus.Confirmed)
        {
            return $"№{number} artıq təsdiqlənib.";
        }

        if (booking.Range.Start < BakuTime.DayOf(now))
        {
            return $"№{number}: giriş günü keçib, təsdiqlənmədi.";
        }

        // Paneldə indicə bağlanan gün də sayılır, ona görə saytın təqvimi yox, blokların özü oxunur.
        var taken = await blocks.GetBlocksAsync(UnitHierarchy.OccupancySources(booking.Unit), booking.Range, cancellationToken).ConfigureAwait(false);
        var closed = await closures.GetAsync(booking.Range, cancellationToken).ConfigureAwait(false);
        var waiting = await bookings.GetWaitingAsync(booking.Range, now, cancellationToken).ConfigureAwait(false);

        if (taken.Count > 0 || Closures.Closing(booking.Unit, closed).Any()
            || waiting.Any(other => other.Id != booking.Id && other.Conflicts(booking.Unit, booking.Range)))
        {
            return $"⛔ №{number} təsdiqlənmədi: bu günlər artıq tutulub. Beh gəlibsə, qonağa qaytarın və ya başqa gün təklif edin.\n\n{Describe(booking)}";
        }

        booking.Confirm(now);
        bookings.Close(
            CalendarBlock.CreateManual(booking.Unit, booking.Range, Actor, now, $"Qubi №{number}"),
            AuditEntry.Record("block.created", Actor, $"Manual {booking.Range}", now, booking.Unit));
        await bookings.SaveAsync(cancellationToken).ConfigureAwait(false);

        return $"✅ Təsdiqləndi, günlər bağlandı.\n\n{Describe(booking)}\n\n"
            + $"{ChangeHold.Delay.TotalSeconds:0} saniyədən sonra platformaları yeniləmək üçün ayrıca mesaj gələcək.";
    }

    private async Task<string> AnswerAsync(int number, bool isAccepted, CancellationToken cancellationToken)
    {
        var request = await discounts.FindAsync(number, cancellationToken).ConfigureAwait(false);

        if (request is null)
        {
            return $"Endirim istəyi {number} tapılmadı.";
        }

        if (!request.Answer(isAccepted))
        {
            return $"Endirim istəyi {number} üçün cavab artıq verilib: {(request.IsAccepted == true ? "hə" : "yox")}.";
        }

        await discounts.SaveAsync(cancellationToken).ConfigureAwait(false);
        return isAccepted
            ? $"✅ Qəbul edildi: {request.WantedTotal} AZN. Qonaq yenidən yazanda Qubi deyəcək."
            : $"Qiymət {request.Total} AZN qalır. Qonaq yenidən yazanda Qubi deyəcək.";
    }

    [GeneratedRegex("^/(?<name>beh|close|he|yox)[_ ](?<number>[0-9]{1,9})$", RegexOptions.CultureInvariant)]
    private static partial Regex Decision();
}
