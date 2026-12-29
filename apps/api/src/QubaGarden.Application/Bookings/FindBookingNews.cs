using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Alerts;
using QubaGarden.Domain.Bookings;

namespace QubaGarden.Application.Bookings;

/// <summary>Sahibkara göndəriləcək yeni istəklər. Göndərmir.</summary>
public sealed class FindBookingNews(IBookingStore bookings, IDiscountStore discounts, TimeProvider timeProvider)
{
    /// <param name="toldUntil"><c>null</c> — ilk işə düşmə: köhnə istəklər bildirilmir.</param>
    public async Task<(IReadOnlyList<BotMessage> Messages, DateTimeOffset ToldUntil)> ExecuteAsync(
        DateTimeOffset? toldUntil, CancellationToken cancellationToken = default)
    {
        var until = timeProvider.GetUtcNow() - FindAlerts.CommitDelay;

        if (toldUntil is not { } since || since >= until)
        {
            return ([], toldUntil ?? until);
        }

        List<(DateTimeOffset At, BotMessage Message)> news = [];

        foreach (var booking in await bookings.GetChangedAsync(since, until, cancellationToken).ConfigureAwait(false))
        {
            var about = ManageBookings.Describe(booking);
            BotButton[] confirm = [ManageBookings.ConfirmButton(booking)];

            if (IsNew(booking.CreatedAt))
            {
                news.Add((booking.CreatedAt, new BotMessage(
                    $"🆕 Yeni istək\n{about}\n\nGünlər saat {BakuTime.TimeOf(booking.ExpiresAt):HH\\:mm} olana qədər saxlanılır. Beh gələndə düyməni basın.", confirm)));
            }

            if (booking.SaidPaidAt is { } paidAt && IsNew(paidAt))
            {
                news.Add((paidAt, new BotMessage($"💰 Qonaq behi göndərdiyini yazır. Hesabınızı yoxlayın.\n{about}", confirm)));
            }

            if (booking.ConfirmedAt is null && IsNew(booking.ExpiresAt))
            {
                news.Add((booking.ExpiresAt, new BotMessage($"⌛ Vaxt bitdi, günlər yenidən boşdur.\n{about}\n\nBeh sonra gəlsə, düyməni basın.", confirm)));
            }
        }

        foreach (var request in await discounts.GetAskedAsync(since, until, cancellationToken).ConfigureAwait(false))
        {
            news.Add((request.CreatedAt, new BotMessage(
                $"🏷 Endirim istəyi {request.Number}\n{FindAlerts.NameOf(request.Unit)}\n{BlockNews.Format(request.Range)}\n"
                + $"Qiymət: {request.Total} AZN. Qonaq istəyir: {request.WantedTotal} AZN.",
                ManageBookings.AnswerButtons(request))));
        }

        return ([.. news.OrderBy(item => item.At).Select(item => item.Message)], until);

        bool IsNew(DateTimeOffset at) => at > since && at <= until;
    }
}
