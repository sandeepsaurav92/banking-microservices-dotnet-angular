using BuildingBlocks.Common;
using Microsoft.AspNetCore.Mvc;
using Notification.API.Services;
using Notification.API.Templates;

namespace Notification.API.Controllers;

public record WelcomeNotification(string Email, string? PhoneNumber, string FullName);
public record OtpNotification(string Email, string? PhoneNumber, string Code);
public record TransactionNotification(string Email, string? PhoneNumber, string Type,
    decimal Amount, decimal BalanceAfter);

/// <summary>
/// Internal notification endpoints called by Identity (welcome) and
/// Transaction (money alerts) services. Protected by the internal API key.
/// Production upgrade: publish events to Azure Service Bus and let this
/// service consume them, so senders never block on email/SMS delivery.
/// </summary>
[ApiController]
[Route("api/internal/notifications")]
public sealed class NotificationsController(
    IEmailSender email, ISmsSender sms, IConfiguration config,
    ILogger<NotificationsController> logger) : ControllerBase
{
    private const decimal LowBalanceThreshold = 1000m;

    private void EnsureInternalCaller()
    {
        var expected = config["InternalApi:Key"];
        if (string.IsNullOrWhiteSpace(expected)
            || !Request.Headers.TryGetValue("X-Internal-Key", out var provided)
            || provided != expected)
            throw new UnauthorizedAppException("Internal caller not authorised.");
    }

    [HttpPost("welcome")]
    public async Task<IActionResult> Welcome(WelcomeNotification n, CancellationToken ct)
    {
        EnsureInternalCaller();
        var (subject, html, smsText) = NotificationTemplates.Welcome(n.FullName);
        await SendBothAsync(n.Email, n.PhoneNumber, subject, html, smsText, ct);
        return Accepted();
    }

    [HttpPost("otp")]
    public async Task<IActionResult> Otp(OtpNotification n, CancellationToken ct)
    {
        EnsureInternalCaller();
        var (subject, html, smsText) = NotificationTemplates.Otp(n.Code);
        await SendBothAsync(n.Email, n.PhoneNumber, subject, html, smsText, ct);
        return Accepted();
    }

    [HttpPost("transaction-alert")]
    public async Task<IActionResult> TransactionAlert(
        TransactionNotification n, CancellationToken ct)
    {
        EnsureInternalCaller();
        var lowBalance = n.BalanceAfter < LowBalanceThreshold;
        var (subject, html, smsText) = NotificationTemplates.TransactionAlert(
            n.Type, n.Amount, n.BalanceAfter, lowBalance);
        await SendBothAsync(n.Email, n.PhoneNumber, subject, html, smsText, ct);
        return Accepted();
    }

    private async Task SendBothAsync(string toEmail, string? phone, string subject,
        string html, string smsText, CancellationToken ct)
    {
        // Email and SMS are independent: one failing must not block the other.
        try { await email.SendAsync(toEmail, subject, html, ct); }
        catch (Exception ex) { logger.LogError(ex, "Email send failed for {Email}", toEmail); }
        try { await sms.SendAsync(phone ?? string.Empty, smsText, ct); }
        catch (Exception ex) { logger.LogError(ex, "SMS send failed for {Phone}", phone); }
    }
}
