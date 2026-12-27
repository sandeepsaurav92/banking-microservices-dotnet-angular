namespace Transaction.API.Domain;

public enum TransactionType { Deposit, Withdrawal, TransferOut, TransferIn }
public enum TransactionStatus { Completed, Failed }

/// <summary>One ledger entry. A transfer creates two entries (out + in).</summary>
public sealed class BankTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public Guid? CounterpartyAccountId { get; set; }
    public TransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public TransactionStatus Status { get; set; } = TransactionStatus.Completed;
    public string? Description { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
