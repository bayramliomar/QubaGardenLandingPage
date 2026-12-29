using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Alerts;
using QubaGarden.Domain.Bookings;

namespace QubaGarden.Application.Bookings;

/// <summary>Sahibkara göndəriləcək yeni istəklər. Göndərmir.</summary>
public sealed class FindBookingNews(IBookingStore bookings, IDiscountStore discounts, TimeProvider timeProvider)
{
    /// <param name="toldUntil"><c>null</c> — ilk işə düşmə: köhnə istəklər bildirilmir.</param>
    public async Task<(IReadOnlyList<string> Messages, DateTimeOffset ToldUntil)> ExecuteAsync(
        DateTimeOffset? toldUntil, CancellationToken cancellationToken = default)
    {
        var until = timeProvider.GetUtcNow() - FindAlerts.CommitDelay;

        if (toldUntil is not { } since || since >= until)
        {
            return ([], toldUntil ?? until);
        }

        List<(DateTimeOffset At, string Text)> news = [];

        foreach (var booking in await bookings.GetChangedAsync(since, until, cancellationToken).ConfigureAwait(false))
        {
            var about = ManageBookings.Describe(booking);
            var confirm = $"Beh gələndə basın: {ManageBookings.ConfirmCommand(booking)}";

            if (IsNew(booking.CreatedAt))
            {
                news.Add((booking.CreatedAt,
                    $"🆕 Yeni istək\n{about}\n\nGünlər {BakuTime.TimeOf(booking.ExpiresAt):HH\\:mm}-a qədər saxlanılır.\n{confirm}"));
            }

            if (booking.SaidPaidAt is { } paidAt && IsNew(paidAt))
            {
                news.Add((paidAt, $"💰 Qonaq behi göndərdiyini yazır. Hesabınızı yoxlayın.\n{about}\n\n{confirm}"));
            }

            if (booking.ConfirmedAt is null && IsNew(booking.ExpiresAt))
            {
                news.Add((booking.ExpiresAt, $"⌛ Vaxt bitdi, günlər yenidən boşdur.\n{about}\n\nBeh sonra gəlsə, basın: {ManageBookings.ConfirmCommand(booking)}"));
            }
        }

        foreach (var request in await discounts.GetAskedAsync(since, until, cancellationToken).ConfigureAwait(false))
        {
            news.Add((request.CreatedAt,
                $"🏷 Endirim istəyi {request.Number}\n{FindAlerts.NameOf(request.Unit)}\n{BlockNews.Format(request.Range)}\n"
                + $"Qiymət: {request.Total} AZN. Qonaq istəyir: {request.WantedTotal} AZN.\n\n"
                + $"Razısınız: {ManageBookings.AcceptCommand(request)}\nRazı deyilsiniz: {ManageBookings.RefuseCommand(request)}"));
        }

        return ([.. news.OrderBy(item => item.At).Select(item => item.Text)], until);

        bool IsNew(DateTimeOffset at) => at > since && at <= until;
    }
}
