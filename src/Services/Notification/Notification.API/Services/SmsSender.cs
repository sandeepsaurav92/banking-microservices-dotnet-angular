using System.Net.Http.Headers;
using System.Text;

namespace Notification.API.Services;

/// <summary>SMS abstraction so providers (Twilio, Azure Communication Services) can swap.</summary>
public interface ISmsSender
{
    Task SendAsync(string toPhoneNumber, string message, CancellationToken ct);
}

/// <summary>
/// SMS via the Twilio REST API (no SDK needed). AccountSid/AuthToken/FromNumber
/// come from configuration (Azure Key Vault in the cloud). When Twilio is not
/// configured (local dev) or no phone number is known, the SMS is logged
/// instead of sent. Azure Communication Services is the Azure-native
/// alternative behind the same interface.
/// </summary>
public sealed class TwilioSmsSender(
    IConfiguration config, IHttpClientFactory httpFactory,
    ILogger<TwilioSmsSender> logger) : ISmsSender
{
    public async Task SendAsync(string toPhoneNumber, string message, CancellationToken ct)
    {
        var accountSid = config["Twilio:AccountSid"];
        var authToken = config["Twilio:AuthToken"];
        var from = config["Twilio:FromNumber"];
        if (string.IsNullOrWhiteSpace(accountSid)
            || string.IsNullOrWhiteSpace(authToken)
            || string.IsNullOrWhiteSpace(from)
            || string.IsNullOrWhiteSpace(toPhoneNumber))
        {
            logger.LogInformation(
                "[SMS log-only, Twilio not configured or no phone] To={To} Message={Message}",
                toPhoneNumber, message);
            return;
        }
        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://api.twilio.com/2010-04-01/Accounts/{accountSid}/Messages.json");
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes($"{accountSid}:{authToken}")));
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["To"] = toPhoneNumber, ["From"] = from, ["Body"] = message
        });
        using var response = await httpFactory.CreateClient().SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        logger.LogInformation("SMS sent to {To}", toPhoneNumber);
    }
}
