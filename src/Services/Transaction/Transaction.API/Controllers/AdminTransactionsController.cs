using BuildingBlocks.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Transaction.API.Application;
using Transaction.API.Data;

namespace Transaction.API.Controllers;

/// <summary>Admin-only recent transactions across all customers (dashboard).</summary>
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/transactions")]
public sealed class AdminTransactionsController(TransactionDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TransactionDto>>>> GetRecent(
        [FromQuery] int take = 50, CancellationToken ct = default)
    {
        var list = await db.Transactions.AsNoTracking()
            .OrderByDescending(t => t.CreatedAtUtc)
            .Take(Math.Clamp(take, 1, 200)).ToListAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<TransactionDto>>.Ok(
            list.Select(TransactionDto.From).ToList()));
    }
}
