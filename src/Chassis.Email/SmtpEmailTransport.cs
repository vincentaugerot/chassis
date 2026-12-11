using System.Net.Mail;
using System.Net.Mime;

namespace Chassis.Email;

// Sends through an SMTP server without authentication nor TLS, such as Mailpit in development and in the Playwright journeys
//. Never in production: Railway blocks outgoing SMTP on its smaller plans, and the provider goes through HTTPS.
// SMTP takes no idempotency key: a server of development receives an e-mail twice when it is sent twice.
public sealed class SmtpEmailTransport(string host, int port) : IEmailTransport
{
    public async Task<string?> SendAsync(EmailMessage message, string idempotencyKey, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        using var mail = new MailMessage(new MailAddress(message.From), new MailAddress(message.To))
        {
            Subject = message.Subject,
            SubjectEncoding = System.Text.Encoding.UTF8,
            BodyEncoding = System.Text.Encoding.UTF8,
        };
        if (message.ReplyTo is { } replyTo)
            mail.ReplyToList.Add(new MailAddress(replyTo));
        mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(message.Text, System.Text.Encoding.UTF8, MediaTypeNames.Text.Plain));
        mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(message.Html, System.Text.Encoding.UTF8, MediaTypeNames.Text.Html));

        using var client = new SmtpClient(host, port) { EnableSsl = false, DeliveryMethod = SmtpDeliveryMethod.Network };
        try
        {
            await client.SendMailAsync(mail, cancellationToken);
        }
        catch (SmtpException exception)
        {
            throw new EmailTransportException($"The SMTP server {host}:{port} refused the e-mail ({exception.StatusCode}).", exception);
        }

        return null;
    }
}
