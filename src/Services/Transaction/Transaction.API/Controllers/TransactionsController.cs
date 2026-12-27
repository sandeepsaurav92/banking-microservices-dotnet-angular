using System.Security.Claims;
using BuildingBlocks.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Transaction.API.Application;
using Transaction.API.Application.Commands;
using Transaction.API.Application.Queries;

namespace Transaction.API.Controllers;

public record DepositRequest(Guid AccountId, decimal Amount, string? Description);
public record WithdrawRequest(Guid AccountId, decimal Amount, string? Description);
public record TransferRequest(Guid FromAccountId, Guid ToAccountId, decimal Amount,
    string? Description);

/// <summary>Thin controller delegating to CQRS handlers via MediatR.</summary>
[ApiController]
[Authorize]
[Route("api/transactions")]
public sealed class TransactionsController(IMediator mediator) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue("sub")!);
    private bool IsAdmin => User.IsInRole("Admin");

    [HttpPost("deposit")]
    public async Task<ActionResult<ApiResponse<TransactionDto>>> Deposit(
        DepositRequest r, CancellationToken ct)
        => Ok(ApiResponse<TransactionDto>.Ok(await mediator.Send(
            new DepositCommand(r.AccountId, UserId, r.Amount, r.Description), ct),
            "Deposit successful."));

    [HttpPost("withdraw")]
    public async Task<ActionResult<ApiResponse<TransactionDto>>> Withdraw(
        WithdrawRequest r, CancellationToken ct)
        => Ok(ApiResponse<TransactionDto>.Ok(await mediator.Send(
            new WithdrawCommand(r.AccountId, UserId, r.Amount, r.Description), ct),
            "Withdrawal successful."));

    [HttpPost("transfer")]
    public async Task<ActionResult<ApiResponse<TransactionDto>>> Transfer(
        TransferRequest r, CancellationToken ct)
        => Ok(ApiResponse<TransactionDto>.Ok(await mediator.Send(
            new TransferCommand(r.FromAccountId, r.ToAccountId, UserId, r.Amount,
                r.Description), ct), "Transfer successful."));

    [HttpGet("account/{accountId:guid}")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TransactionDto>>>> History(
        Guid accountId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<TransactionDto>>.Ok(await mediator.Send(
            new GetTransactionHistoryQuery(accountId, UserId, IsAdmin, page, pageSize), ct)));
}
