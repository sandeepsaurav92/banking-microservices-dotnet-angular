using BuildingBlocks.Common;
using BuildingBlocks.Notifications;
using FluentValidation;
using MediatR;
using Transaction.API.Data;
using Transaction.API.Domain;
using Microsoft.EntityFrameworkCore;
using Transaction.API.Services;

namespace Transaction.API.Application.Commands;

// CQRS commands for money movement. Each handler: verify ownership via the
// Account service, adjust the balance there, then write the ledger entry here.
// NOTE (interview honesty): this is not a distributed transaction. Production
// systems add the Outbox pattern / Saga with compensation - see README roadmap.

public record DepositCommand(Guid AccountId, Guid RequestingUserId, decimal Amount,
    string? Description, string RecipientEmail, string? RecipientPhone)
    : IRequest<TransactionDto>;
public record WithdrawCommand(Guid AccountId, Guid RequestingUserId, decimal Amount,
    string? Description, string RecipientEmail, string? RecipientPhone)
    : IRequest<TransactionDto>;
public record TransferCommand(Guid FromAccountId, Guid ToAccountId, Guid RequestingUserId,
    decimal Amount, string? Description, string RecipientEmail, string? RecipientPhone,
    string? OtpCode = null) : IRequest<TransactionDto>;

public sealed class DepositValidator : AbstractValidator<DepositCommand>
{
    public DepositValidator() => RuleFor(c => c.Amount).GreaterThan(0)
        .WithMessage("Amount must be greater than zero.");
}
public sealed class WithdrawValidator : AbstractValidator<WithdrawCommand>
{
    public WithdrawValidator() => RuleFor(c => c.Amount).GreaterThan(0)
        .WithMessage("Amount must be greater than zero.");
}
public sealed class TransferValidator : AbstractValidator<TransferCommand>
{
    public TransferValidator()
    {
        RuleFor(c => c.Amount).GreaterThan(0)
            .WithMessage("Amount must be greater than zero.");
        RuleFor(c => c.ToAccountId).NotEqual(c => c.FromAccountId)
            .WithMessage("Cannot transfer to the same account.");
    }
}

public sealed class DepositHandler(TransactionDbContext db, AccountApiClient accounts,
    NotificationClient notifications)
    : IRequestHandler<DepositCommand, TransactionDto>
{
    public async Task<TransactionDto> Handle(DepositCommand cmd, CancellationToken ct)
    {
        var account = await accounts.GetAccountAsync(cmd.AccountId, ct);
        if (account.OwnerUserId != cmd.RequestingUserId)
            throw new NotFoundException("Account");
        var updated = await accounts.AdjustBalanceAsync(cmd.AccountId, cmd.Amount, ct);
        var entry = new BankTransaction
        {
            AccountId = cmd.AccountId, Type = TransactionType.Deposit,
            Amount = cmd.Amount, BalanceAfter = updated.Balance,
            Description = cmd.Description
        };
        db.Transactions.Add(entry);
        await db.SaveChangesAsync(ct);
        await notifications.SendTransactionAlertAsync(cmd.RecipientEmail,
            cmd.RecipientPhone, "Deposit", cmd.Amount, updated.Balance, ct);
        return TransactionDto.From(entry);
    }
}

public sealed class WithdrawHandler(TransactionDbContext db, AccountApiClient accounts,
    NotificationClient notifications)
    : IRequestHandler<WithdrawCommand, TransactionDto>
{
    public async Task<TransactionDto> Handle(WithdrawCommand cmd, CancellationToken ct)
    {
        var account = await accounts.GetAccountAsync(cmd.AccountId, ct);
        if (account.OwnerUserId != cmd.RequestingUserId)
            throw new NotFoundException("Account");
        if (account.Balance < cmd.Amount)
            throw new BadRequestException("Insufficient balance.");
        var updated = await accounts.AdjustBalanceAsync(cmd.AccountId, -cmd.Amount, ct);
        var entry = new BankTransaction
        {
            AccountId = cmd.AccountId, Type = TransactionType.Withdrawal,
            Amount = cmd.Amount, BalanceAfter = updated.Balance,
            Description = cmd.Description
        };
        db.Transactions.Add(entry);
        await db.SaveChangesAsync(ct);
        await notifications.SendTransactionAlertAsync(cmd.RecipientEmail,
            cmd.RecipientPhone, "Withdrawal", cmd.Amount, updated.Balance, ct);
        return TransactionDto.From(entry);
    }
}

public sealed class TransferHandler(TransactionDbContext db, AccountApiClient accounts,
    NotificationClient notifications, OtpService otp, IConfiguration config)
    : IRequestHandler<TransferCommand, TransactionDto>
{
    public async Task<TransactionDto> Handle(TransferCommand cmd, CancellationToken ct)
    {
        var from = await accounts.GetAccountAsync(cmd.FromAccountId, ct);
        if (from.OwnerUserId != cmd.RequestingUserId)
            throw new NotFoundException("Account");
        if (from.Balance < cmd.Amount)
            throw new BadRequestException("Insufficient balance.");
        _ = await accounts.GetAccountAsync(cmd.ToAccountId, ct); // destination must exist

        // Daily transfer limit (config: Limits:DailyTransfer, default 200000).
        var dailyLimit = config.GetValue("Limits:DailyTransfer", 200000m);
        var todayStart = DateTime.UtcNow.Date;
        var sentToday = await db.Transactions
            .Where(t => t.AccountId == cmd.FromAccountId
                        && t.Type == TransactionType.TransferOut
                        && t.CreatedAtUtc >= todayStart)
            .SumAsync(t => t.Amount, ct);
        if (sentToday + cmd.Amount > dailyLimit)
            throw new BadRequestException(
                $"Daily transfer limit of {dailyLimit:0} would be exceeded " +
                $"(already sent {sentToday:0} today).");

        // Large transfers need a one-time password (email + SMS).
        if (cmd.Amount > otp.Threshold)
            await otp.VerifyAsync(cmd.RequestingUserId, cmd.OtpCode, ct);

        var debited = await accounts.AdjustBalanceAsync(cmd.FromAccountId, -cmd.Amount, ct);
        AccountSnapshot credited;
        try
        {
            credited = await accounts.AdjustBalanceAsync(cmd.ToAccountId, cmd.Amount, ct);
        }
        catch
        {
            // Compensation: put the money back if the credit leg fails.
            await accounts.AdjustBalanceAsync(cmd.FromAccountId, cmd.Amount, ct);
            throw;
        }
        var outEntry = new BankTransaction
        {
            AccountId = cmd.FromAccountId, CounterpartyAccountId = cmd.ToAccountId,
            Type = TransactionType.TransferOut, Amount = cmd.Amount,
            BalanceAfter = debited.Balance, Description = cmd.Description
        };
        var inEntry = new BankTransaction
        {
            AccountId = cmd.ToAccountId, CounterpartyAccountId = cmd.FromAccountId,
            Type = TransactionType.TransferIn, Amount = cmd.Amount,
            BalanceAfter = credited.Balance, Description = cmd.Description
        };
        db.Transactions.AddRange(outEntry, inEntry);
        await db.SaveChangesAsync(ct);
        await notifications.SendTransactionAlertAsync(cmd.RecipientEmail,
            cmd.RecipientPhone, "Transfer", cmd.Amount, debited.Balance, ct);
        return TransactionDto.From(outEntry);
    }
}
