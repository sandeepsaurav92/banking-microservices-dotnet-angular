using Transaction.API.Domain;

namespace Transaction.API.Application;

public record TransactionDto(Guid Id, Guid AccountId, Guid? CounterpartyAccountId,
    string Type, decimal Amount, decimal BalanceAfter, string Status,
    string? Description, DateTime CreatedAtUtc)
{
    public static TransactionDto From(BankTransaction t) => new(
        t.Id, t.AccountId, t.CounterpartyAccountId, t.Type.ToString(), t.Amount,
        t.BalanceAfter, t.Status.ToString(), t.Description, t.CreatedAtUtc);
}
