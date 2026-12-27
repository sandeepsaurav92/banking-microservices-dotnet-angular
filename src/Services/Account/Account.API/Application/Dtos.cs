using Account.API.Domain;

namespace Account.API.Application;

public record AccountDto(Guid Id, string AccountNumber, string Type, decimal Balance,
    string Currency, string Status, DateTime CreatedAtUtc)
{
    public static AccountDto From(BankAccount a) => new(
        a.Id, a.AccountNumber, a.Type.ToString(), a.Balance,
        a.Currency, a.Status.ToString(), a.CreatedAtUtc);
}
