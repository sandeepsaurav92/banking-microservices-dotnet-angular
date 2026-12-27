using System.Security.Cryptography;
using System.Text;
using Identity.API.Data;
using Identity.API.Domain;
using Microsoft.EntityFrameworkCore;

namespace Identity.API.Services;

/// <summary>
/// Issues, rotates and revokes refresh tokens. Access tokens stay short-lived
/// (60 min); refresh tokens (7 days) let the Angular app stay logged in.
/// Rotation: every refresh revokes the old token and issues a new one, so a
/// stolen token is detected when the real client next refreshes.
/// </summary>
public sealed class RefreshTokenService(IdentityDbContext db)
{
    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public async Task<string> IssueAsync(Guid userId, CancellationToken ct)
    {
        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId,
            TokenHash = Hash(raw),
            ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
        });
        await db.SaveChangesAsync(ct);
        return raw;
    }

    /// <summary>Validates + rotates. Returns the user, or null if invalid/revoked/expired.</summary>
    public async Task<(User User, string NewToken)?> RotateAsync(string raw, CancellationToken ct)
    {
        var hash = Hash(raw);
        var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (stored is null || !stored.IsActive) return null;
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == stored.UserId, ct);
        if (user is null) return null;
        stored.RevokedAtUtc = DateTime.UtcNow; // rotation: old token dies here
        var newToken = await IssueAsync(user.Id, ct);
        return (user, newToken);
    }

    public async Task RevokeAsync(string raw, CancellationToken ct)
    {
        var hash = Hash(raw);
        var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (stored is not null && stored.RevokedAtUtc is null)
        {
            stored.RevokedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
        }
    }
}
