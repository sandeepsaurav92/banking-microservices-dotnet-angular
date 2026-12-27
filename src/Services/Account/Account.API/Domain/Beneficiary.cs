namespace Account.API.Domain;

/// <summary>A saved payee: transfer to a beneficiary instead of typing account ids.</summary>
public sealed class Beneficiary
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OwnerUserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid DestinationAccountId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
