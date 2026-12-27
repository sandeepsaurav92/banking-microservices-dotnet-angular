using System.Security.Cryptography;
using System.Text;
using BuildingBlocks.Common;
using BuildingBlocks.Notifications;
using Microsoft.EntityFrameworkCore;
using Transaction.API.Data;
using Transaction.API.Domain;

namespace Transaction.API.Services;

/// <summary>
/// OTP for large transfers: generate a 6-digit code, store only its hash
/// with a 5-minute expiry, deliver via email+SMS through the Notification
/// service, and verify (single use) before the transfer executes.
/// </summary>
public sealed class OtpService(
    TransactionDbContext db, NotificationClient notifications, IConfiguration config)
{
    /// <summary>Transfers above this amount need an OTP (config: Otp:Threshold).</summary>
    public decimal Threshold => config.GetValue("Otp:Threshold", 50000m);

    private static string Hash(Guid userId, string code) =>
        Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes($"{userId}:{code}")));

    public async Task SendAsync(Guid userId, string email, string? phone,
        CancellationToken ct)
    {
        var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        db.OtpCodes.Add(new OtpCode
        {
            UserId = userId,
            CodeHash = Hash(userId, code),
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(5)
        });
        await db.SaveChangesAsync(ct);
        await notifications.SendOtpAsync(email, phone, code, ct);
    }

    public async Task VerifyAsync(Guid userId, string? code, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new BadRequestException(
                $"Transfers above {Threshold:0} require an OTP. Request one first.");
        var hash = Hash(userId, code.Trim());
        var otp = await db.OtpCodes
            .Where(o => o.UserId == userId && o.CodeHash == hash
                        && o.UsedAtUtc == null && o.ExpiresAtUtc > DateTime.UtcNow)
            .OrderByDescending(o => o.CreatedAtUtc)
            .FirstOrDefaultAsync(ct)
            ?? throw new BadRequestException("OTP is invalid or expired.");
        otp.UsedAtUtc = DateTime.UtcNow; // single use
        await db.SaveChangesAsync(ct);
    }
}
