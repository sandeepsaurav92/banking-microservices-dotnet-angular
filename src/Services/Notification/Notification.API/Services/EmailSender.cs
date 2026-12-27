using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Notification.API.Services;

/// <summary>Email abstraction so providers (SMTP, SendGrid, ACS Email) can swap.</summary>
public interface IEmailSender
{
    Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct);
}

/// <summary>
/// SMTP email via MailKit. Host/credentials come from configuration
/// (Azure Key Vault in the cloud). When SMTP is not configured (local dev),
/// the email is logged instead of sent, so flows work without a mail server.
/// </summary>
public sealed class SmtpEmailSender(IConfiguration config, ILogger<SmtpEmailSender> logger)
    : IEmailSender
{
    public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct)
    {
        var host = config["Smtp:Host"];
        if (string.IsNullOrWhiteSpace(host))
        {
            logger.LogInformation(
                "[EMAIL log-only, SMTP not configured] To={To} Subject={Subject}", to, subject);
            return;
        }
        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(config["Smtp:From"] ?? "no-reply@banking.local"));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        message.Body = new TextPart("html") { Text = htmlBody };
        using var client = new SmtpClient();
        await client.ConnectAsync(host, config.GetValue("Smtp:Port", 587),
            SecureSocketOptions.StartTls, ct);
        var username = config["Smtp:Username"];
        if (!string.IsNullOrWhiteSpace(username))
            await client.AuthenticateAsync(username, config["Smtp:Password"], ct);
        await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);
        logger.LogInformation("Email sent to {To}: {Subject}", to, subject);
    }
}
