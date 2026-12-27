using Identity.API.Domain;
using Identity.API.Services;
using Microsoft.Extensions.Configuration;
using Notification.API.Templates;
using Xunit;

namespace Banking.UnitTests;

public class IdentityAndNotificationTests
{
    [Fact]
    public void JwtTokenService_IssuesTokenWithExpiry()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "unit-test-signing-key-32-characters-long",
                ["Jwt:Issuer"] = "BankingPlatform",
                ["Jwt:Audience"] = "BankingClients",
                ["Jwt:ExpiryMinutes"] = "60"
            }).Build();
        var service = new JwtTokenService(config);
        var (token, expires) = service.CreateToken(new User
        {
            FullName = "Test User", Email = "test@example.com", Role = "Customer"
        });
        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.True(expires > DateTime.UtcNow.AddMinutes(50));
    }

    [Fact]
    public void TransactionTemplate_LowBalance_AddsWarning()
    {
        var (_, html, sms) = NotificationTemplates.TransactionAlert(
            "Withdrawal", 500, 200, lowBalance: true);
        Assert.Contains("Low balance", html);
        Assert.Contains("Low balance", sms);
    }

    [Fact]
    public void OtpTemplate_ContainsCode()
    {
        var (_, html, sms) = NotificationTemplates.Otp("123456");
        Assert.Contains("123456", html);
        Assert.Contains("123456", sms);
    }
}
