namespace Notification.API.Templates;

/// <summary>Simple HTML email templates + matching short SMS texts.</summary>
public static class NotificationTemplates
{
    private static string Wrap(string title, string body) => $"""
        <div style="font-family:Arial,sans-serif;max-width:560px;margin:auto">
          <h2 style="color:#1457d9">{title}</h2>
          {body}
          <p style="color:#666;font-size:12px">Banking demo app - please do not reply.</p>
        </div>
        """;

    public static (string Subject, string Html, string Sms) Welcome(string fullName) => (
        "Welcome to Banking!",
        Wrap("Welcome!", $"<p>Hi {fullName}, your banking account is ready. " +
            "Log in to open a savings account and start transacting.</p>"),
        $"Welcome {fullName}! Your banking account is ready.");

    public static (string Subject, string Html, string Sms) Otp(string code) => (
        "Your banking OTP",
        Wrap("One-time password",
            $"<p>Your OTP for the large transfer is <strong>{code}</strong>. " +
            "It expires in 5 minutes. Never share it with anyone.</p>"),
        $"Your banking OTP is {code}. Valid for 5 minutes. Do not share it.");

    public static (string Subject, string Html, string Sms) TransactionAlert(
        string type, decimal amount, decimal balanceAfter, bool lowBalance) => (
        $"{type} alert: {amount:0.00}",
        Wrap($"{type} successful",
            $"<p>Amount: <strong>{amount:0.00}</strong></p>" +
            $"<p>Balance after: <strong>{balanceAfter:0.00}</strong></p>" +
            (lowBalance
                ? "<p style=\"color:#b3261e\"><strong>Low balance alert:</strong> " +
                  "your balance is below 1000.</p>"
                : "")),
        $"Banking alert: {type} {amount:0.00}. Balance: {balanceAfter:0.00}." +
        (lowBalance ? " Low balance!" : ""));
}
