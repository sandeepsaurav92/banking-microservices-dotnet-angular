using BuildingBlocks.Common;
using Identity.API.Data;
using Identity.API.Domain;
using BuildingBlocks.Notifications;
using Identity.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Identity.API.Controllers;

public record RegisterRequest(string FullName, string Email, string Password,
    string? PhoneNumber = null);
public record LoginRequest(string Email, string Password);
public record AuthResponse(string Token, DateTime ExpiresAtUtc, string Email, string Role,
    string RefreshToken);
public record RefreshRequest(string RefreshToken);

/// <summary>
/// Authentication endpoints. Passwords are hashed with BCrypt (adaptive, salted);
/// plain-text passwords are never stored. New users get the "Customer" role;
/// an Admin is promoted out-of-band, never via public registration.
/// </summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController(IdentityDbContext db, JwtTokenService tokens,
    NotificationClient notifications, RefreshTokenService refreshTokens) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Register(
        RegisterRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || request.Password.Length < 8)
            throw new BadRequestException("A valid email and a password of at least 8 characters are required.");
        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException("An account with this email already exists.");
        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber)
                ? null : request.PhoneNumber.Trim(),
            Role = "Customer"
        };
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        // Welcome email + SMS (fire-and-forget: never blocks registration).
        await notifications.SendWelcomeAsync(user.Email, user.PhoneNumber, user.FullName, ct);
        var (token, expires) = tokens.CreateToken(user);
        var refresh = await refreshTokens.IssueAsync(user.Id, ct);
        return Ok(ApiResponse<AuthResponse>.Ok(
            new AuthResponse(token, expires, user.Email, user.Role, refresh),
            "Registered successfully."));
    }

    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Login(
        LoginRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        // Same error for unknown email and wrong password (no user enumeration).
        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAppException();
        var (token, expires) = tokens.CreateToken(user);
        var refresh = await refreshTokens.IssueAsync(user.Id, ct);
        return Ok(ApiResponse<AuthResponse>.Ok(
            new AuthResponse(token, expires, user.Email, user.Role, refresh),
            "Logged in successfully."));
    }

    /// <summary>Exchanges a refresh token for a new access token (with rotation).</summary>
    [HttpPost("refresh")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Refresh(
        RefreshRequest request, CancellationToken ct)
    {
        var rotated = await refreshTokens.RotateAsync(request.RefreshToken, ct)
            ?? throw new UnauthorizedAppException("Refresh token is invalid or expired.");
        var (token, expires) = tokens.CreateToken(rotated.User);
        return Ok(ApiResponse<AuthResponse>.Ok(new AuthResponse(
            token, expires, rotated.User.Email, rotated.User.Role, rotated.NewToken)));
    }

    /// <summary>Revokes the refresh token (logout everywhere for that session).</summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(RefreshRequest request, CancellationToken ct)
    {
        await refreshTokens.RevokeAsync(request.RefreshToken, ct);
        return Ok(ApiResponse<object>.Ok(new { }, "Logged out."));
    }
}
