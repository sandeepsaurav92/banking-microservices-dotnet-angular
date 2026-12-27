using Account.API.Data;
using Account.API.Domain;
using BuildingBlocks.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace Account.API.Controllers;

public record BalanceAdjustmentRequest(decimal Amount, bool AllowOverdraft = false);
public record InternalAccountDto(Guid Id, Guid OwnerUserId, decimal Balance, string Status);

/// <summary>
/// Service-to-service endpoints used by the Transaction service.
/// Protected by an internal API key (from Key Vault in Azure; in a real
/// deployment this traffic also stays inside a private network / VNet).
/// </summary>
[ApiController]
[Route("api/internal/accounts")]
public sealed class InternalAccountsController(
    AccountDbContext db, IDistributedCache cache, IConfiguration config) : ControllerBase
{
    private void EnsureInternalCaller()
    {
        var expected = config["InternalApi:Key"];
        if (string.IsNullOrWhiteSpace(expected)
            || !Request.Headers.TryGetValue("X-Internal-Key", out var provided)
            || provided != expected)
            throw new UnauthorizedAppException("Internal caller not authorised.");
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<InternalAccountDto>> Get(Guid id, CancellationToken ct)
    {
        EnsureInternalCaller();
        var account = await db.Accounts.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundException("Account");
        return Ok(new InternalAccountDto(account.Id, account.OwnerUserId,
            account.Balance, account.Status.ToString()));
    }

    [HttpGet("beneficiaries/{beneficiaryId:guid}")]
    public async Task<ActionResult<object>> GetBeneficiary(
        Guid beneficiaryId, CancellationToken ct)
    {
        EnsureInternalCaller();
        var beneficiary = await db.Beneficiaries.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == beneficiaryId, ct)
            ?? throw new NotFoundException("Beneficiary");
        return Ok(new
        {
            beneficiary.Id, beneficiary.OwnerUserId, beneficiary.Name,
            beneficiary.DestinationAccountId
        });
    }

    [HttpPost("{id:guid}/adjust-balance")]
    public async Task<ActionResult<InternalAccountDto>> AdjustBalance(
        Guid id, BalanceAdjustmentRequest request, CancellationToken ct)
    {
        EnsureInternalCaller();
        var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundException("Account");
        if (account.Status != AccountStatus.Active)
            throw new BadRequestException("Account is not active.");
        var newBalance = account.Balance + request.Amount;
        if (newBalance < 0 && !request.AllowOverdraft)
            throw new BadRequestException("Insufficient balance.");
        account.Balance = newBalance;
        await db.SaveChangesAsync(ct);
        await cache.RemoveAsync($"account:{account.Id}", ct); // invalidate cached read
        return Ok(new InternalAccountDto(account.Id, account.OwnerUserId,
            account.Balance, account.Status.ToString()));
    }
}
