using FineBank.Application.Notifications;
using FineBank.Infrastructure.Notifications.Email.Configurations;

using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;

using Microsoft.Extensions.Options;

using MimeKit;

namespace FineBank.Infrastructure.Notifications.Email.Services;

public class SmtpEmailSender(IOptions<SmtpOptions> options) : IEmailSender
{
    private const string SenderName = "FineBank";

    private const int ImplicitTlsPort = 465;

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        using var email = new MimeMessage();
        email.From.Add(new MailboxAddress(SenderName, options.Value.FromAddress));
        email.To.Add(new MailboxAddress(string.Empty, message.To));
        email.Subject = message.Subject;
        email.Body = new TextPart("plain") { Text = message.Body };

        using var client = new SmtpClient();
        await client.ConnectAsync(options.Value.Host, options.Value.Port, GetSecurity(options.Value), cancellationToken);
        if (HasLogin(options.Value))
            await client.AuthenticateAsync(options.Value.Username, options.Value.Password, cancellationToken);

        await client.SendAsync(new SendRequest(email), cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }

    private static bool HasLogin(SmtpOptions options) => options.Username.Length > 0;

    private static SecureSocketOptions GetSecurity(SmtpOptions options)
    {
        if (options.Port == ImplicitTlsPort)
            return SecureSocketOptions.SslOnConnect;

        return HasLogin(options) ? SecureSocketOptions.StartTls : SecureSocketOptions.None;
    }
}
