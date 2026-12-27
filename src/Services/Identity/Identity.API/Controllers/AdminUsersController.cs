using BuildingBlocks.Common;
using Identity.API.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Identity.API.Controllers;

public record AdminUserDto(Guid Id, string FullName, string Email, string? PhoneNumber,
    string Role, DateTime CreatedAtUtc);

/// <summary>Admin-only user listing for the admin dashboard.</summary>
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/users")]
public sealed class AdminUsersController(IdentityDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AdminUserDto>>>> GetAll(
        CancellationToken ct)
    {
        var users = await db.Users.AsNoTracking()
            .OrderByDescending(u => u.CreatedAtUtc)
            .Select(u => new AdminUserDto(u.Id, u.FullName, u.Email, u.PhoneNumber,
                u.Role, u.CreatedAtUtc))
            .ToListAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<AdminUserDto>>.Ok(users));
    }
}
