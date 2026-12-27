namespace Account.API.Domain;

public enum AccountType { Savings, Current }
public enum AccountStatus { Active, Closed }

/// <summary>A customer's bank account. Balance changes only via the Transaction service.</summary>
public sealed class BankAccount
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OwnerUserId { get; set; }
    public string AccountNumber { get; set; } = string.Empty;
    public AccountType Type { get; set; } = AccountType.Savings;
    public decimal Balance { get; set; }
    public string Currency { get; set; } = "INR";
    public AccountStatus Status { get; set; } = AccountStatus.Active;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
