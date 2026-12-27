using System.Security.Claims;
using BuildingBlocks.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Transaction.API.Application;
using Transaction.API.Application.Commands;
using System.Text;
using Transaction.API.Application.Queries;
using Transaction.API.Services;

namespace Transaction.API.Controllers;

public record DepositRequest(Guid AccountId, decimal Amount, string? Description);
public record WithdrawRequest(Guid AccountId, decimal Amount, string? Description);
public record TransferRequest(Guid FromAccountId, Guid ToAccountId, decimal Amount,
    string? Description, string? OtpCode = null);
public record TransferToBeneficiaryRequest(Guid FromAccountId, Guid BeneficiaryId,
    decimal Amount, string? Description, string? OtpCode = null);

/// <summary>Thin controller delegating to CQRS handlers via MediatR.</summary>
[ApiController]
[Authorize]
[Route("api/transactions")]
public sealed class TransactionsController(IMediator mediator, OtpService otp,
    AccountApiClient accounts) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue("sub")!);
    private bool IsAdmin => User.IsInRole("Admin");
    // Email/phone for alerts come from the JWT claims issued by Identity.
    private string Email => User.FindFirstValue(ClaimTypes.Email)
        ?? User.FindFirstValue("email") ?? string.Empty;
    private string? Phone => User.FindFirstValue("phone_number");

    [HttpPost("deposit")]
    public async Task<ActionResult<ApiResponse<TransactionDto>>> Deposit(
        DepositRequest r, CancellationToken ct)
        => Ok(ApiResponse<TransactionDto>.Ok(await mediator.Send(
            new DepositCommand(r.AccountId, UserId, r.Amount, r.Description, Email, Phone), ct),
            "Deposit successful."));

    [HttpPost("withdraw")]
    public async Task<ActionResult<ApiResponse<TransactionDto>>> Withdraw(
        WithdrawRequest r, CancellationToken ct)
        => Ok(ApiResponse<TransactionDto>.Ok(await mediator.Send(
            new WithdrawCommand(r.AccountId, UserId, r.Amount, r.Description, Email, Phone), ct),
            "Withdrawal successful."));

    [HttpPost("transfer")]
    public async Task<ActionResult<ApiResponse<TransactionDto>>> Transfer(
        TransferRequest r, CancellationToken ct)
        => Ok(ApiResponse<TransactionDto>.Ok(await mediator.Send(
            new TransferCommand(r.FromAccountId, r.ToAccountId, UserId, r.Amount,
                r.Description, Email, Phone, r.OtpCode), ct), "Transfer successful."));

    /// <summary>Sends an OTP (email + SMS) for a large transfer.</summary>
    [HttpPost("otp/send")]
    public async Task<IActionResult> SendOtp(CancellationToken ct)
    {
        await otp.SendAsync(UserId, Email, Phone, ct);
        return Ok(ApiResponse<object>.Ok(new { },
            "OTP sent to your email and mobile. Valid for 5 minutes."));
    }

    /// <summary>Transfer to a saved beneficiary (payee).</summary>
    [HttpPost("transfer-to-beneficiary")]
    public async Task<ActionResult<ApiResponse<TransactionDto>>> TransferToBeneficiary(
        TransferToBeneficiaryRequest r, CancellationToken ct)
    {
        var beneficiary = await accounts.GetBeneficiaryAsync(r.BeneficiaryId, ct);
        if (beneficiary.OwnerUserId != UserId)
            throw new BuildingBlocks.Common.NotFoundException("Beneficiary");
        return Ok(ApiResponse<TransactionDto>.Ok(await mediator.Send(
            new TransferCommand(r.FromAccountId, beneficiary.DestinationAccountId,
                UserId, r.Amount, r.Description ?? $"To {beneficiary.Name}",
                Email, Phone, r.OtpCode), ct), "Transfer successful."));
    }

    /// <summary>Downloads the account statement as CSV (PDF is a roadmap item).</summary>
    [HttpGet("account/{accountId:guid}/statement")]
    public async Task<IActionResult> Statement(Guid accountId,
        [FromQuery] DateTime? from = null, [FromQuery] DateTime? to = null,
        CancellationToken ct = default)
    {
        var history = await mediator.Send(
            new GetTransactionHistoryQuery(accountId, UserId, IsAdmin, 1, 100), ct);
        var rows = history
            .Where(t => (from is null || t.CreatedAtUtc >= from)
                        && (to is null || t.CreatedAtUtc <= to))
            .OrderBy(t => t.CreatedAtUtc);
        var csv = new StringBuilder("Date,Type,Amount,BalanceAfter,Description\n");
        foreach (var t in rows)
            csv.AppendLine($"{t.CreatedAtUtc:yyyy-MM-dd HH:mm:ss},{t.Type}," +
                $"{t.Amount:0.00},{t.BalanceAfter:0.00},\"{t.Description ?? ""}\"");
        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv",
            $"statement-{accountId}.csv");
    }

    [HttpGet("account/{accountId:guid}")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TransactionDto>>>> History(
        Guid accountId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<TransactionDto>>.Ok(await mediator.Send(
            new GetTransactionHistoryQuery(accountId, UserId, IsAdmin, page, pageSize), ct)));
}
