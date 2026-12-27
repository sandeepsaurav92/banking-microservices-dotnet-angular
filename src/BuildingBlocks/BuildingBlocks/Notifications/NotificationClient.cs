using System.Net.Http.Json;

namespace BuildingBlocks.Notifications;

/// <summary>
/// Fire-and-forget client other services use to request email+SMS alerts.
/// Failures are logged, never thrown: a notification problem must not fail a
/// registration or a money movement. Production upgrade: publish an event to
/// Azure Service Bus instead of calling over HTTP.
/// </summary>
public sealed class NotificationClient(
    HttpClient http, ILogger<NotificationClient> logger)
{
    public async Task SendWelcomeAsync(string email, string? phone, string fullName,
        CancellationToken ct = default)
    {
        try
        {
            using var response = await http.PostAsJsonAsync(
                "api/internal/notifications/welcome",
                new { Email = email, PhoneNumber = phone, FullName = fullName }, ct);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Welcome notification failed for {Email}", email);
        }
    }

    public async Task SendOtpAsync(string email, string? phone, string code,
        CancellationToken ct = default)
    {
        try
        {
            using var response = await http.PostAsJsonAsync(
                "api/internal/notifications/otp",
                new { Email = email, PhoneNumber = phone, Code = code }, ct);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "OTP notification failed for {Email}", email);
        }
    }

    public async Task SendTransactionAlertAsync(string email, string? phone, string type,
        decimal amount, decimal balanceAfter, CancellationToken ct = default)
    {
        try
        {
            using var response = await http.PostAsJsonAsync(
                "api/internal/notifications/transaction-alert",
                new
                {
                    Email = email, PhoneNumber = phone, Type = type,
                    Amount = amount, BalanceAfter = balanceAfter
                }, ct);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Transaction notification failed for {Email}", email);
        }
    }
}
