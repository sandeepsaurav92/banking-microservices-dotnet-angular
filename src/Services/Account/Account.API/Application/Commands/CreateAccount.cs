using Account.API.Data;
using Account.API.Domain;
using FluentValidation;
using MediatR;

namespace Account.API.Application.Commands;

// CQRS: a Command changes state. It has one handler and its own validator.
public record CreateAccountCommand(Guid OwnerUserId, AccountType Type, decimal OpeningBalance)
    : IRequest<AccountDto>;

public sealed class CreateAccountValidator : AbstractValidator<CreateAccountCommand>
{
    public CreateAccountValidator()
    {
        RuleFor(c => c.OwnerUserId).NotEmpty();
        RuleFor(c => c.OpeningBalance).GreaterThanOrEqualTo(0)
            .WithMessage("Opening balance cannot be negative.");
    }
}

public sealed class CreateAccountHandler(AccountDbContext db)
    : IRequestHandler<CreateAccountCommand, AccountDto>
{
    public async Task<AccountDto> Handle(CreateAccountCommand cmd, CancellationToken ct)
    {
        var account = new BankAccount
        {
            OwnerUserId = cmd.OwnerUserId,
            Type = cmd.Type,
            Balance = cmd.OpeningBalance,
            // Demo account number; a real bank uses a checked numbering scheme.
            AccountNumber = $"AC{Random.Shared.NextInt64(1000000000, 9999999999)}"
        };
        db.Accounts.Add(account);
        await db.SaveChangesAsync(ct);
        return AccountDto.From(account);
    }
}
