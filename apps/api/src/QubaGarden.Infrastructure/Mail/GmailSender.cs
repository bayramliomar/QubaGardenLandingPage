using System.Net;
using System.Net.Mail;
using System.Text;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Partnership;

namespace QubaGarden.Infrastructure.Mail;

/// <summary>Məktubu Gmail ilə göndərir. Yalnız <c>smtp.gmail.com</c>-a, yalnız şifrəli əlaqə ilə qoşulur.</summary>
internal sealed class GmailSender(MailOptions options) : IOfferMail
{
    public const string Host = "smtp.gmail.com";

    private const int Port = 587;

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    public async Task SendAsync(Offer offer, CancellationToken cancellationToken)
    {
        using var message = Compose(offer, options.Address);
        // EnableSsl: server şifrəli əlaqəyə keçmirsə, şifrə göndərilmir, xəta olur.
        using var client = new SmtpClient(Host, Port)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(options.Address, options.Password),
        };
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(Timeout);

        try
        {
            await client.SendMailAsync(message, limit.Token).ConfigureAwait(false);
        }
        catch (Exception error) when (
            error is SmtpException or IOException or InvalidOperationException or System.Security.Authentication.AuthenticationException
            || (error is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            // Gmail-in öz mətni yazılmır: içində ünvan ola bilər.
            var reason = error is SmtpException smtp ? smtp.StatusCode.ToString() : error.GetType().Name;
            throw new OfferMailException($"Məktub getmədi: {reason}");
        }
    }

    /// <summary>Mövzu sətrində göndərənin yazdığı heç nə yoxdur; "Cavab ver" ona gedir.</summary>
    internal static MailMessage Compose(Offer offer, string address)
    {
        var message = new MailMessage
        {
            From = new MailAddress(address, "Quba Garden Resort saytı", Encoding.UTF8),
            Subject = $"Əməkdaşlıq təklifi: {offer.Topic}",
            SubjectEncoding = Encoding.UTF8,
            Body = $"Ad: {offer.Name}\nE-poçt: {offer.Email}\nMövzu: {offer.Topic}\n\n{offer.Text}\n\n"
                + "--\nSaytın \"Əməkdaşlıq\" səhifəsindən yazılıb. \"Cavab ver\" bassanız, məktub göndərənə gedəcək.\n",
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = false,
        };
        message.To.Add(new MailAddress(address));
        message.ReplyToList.Add(new MailAddress(offer.Email));
        return message;
    }
}
