namespace Transaction.API.Domain;

/// <summary>
/// One-time password for large transfers. Only the SHA-256 hash is stored,
/// with a 5-minute expiry and single use. (Redis with TTL is the alternative;
/// DB keeps it simple and auditable here.)
/// </summary>
public sealed class OtpCode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? UsedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
