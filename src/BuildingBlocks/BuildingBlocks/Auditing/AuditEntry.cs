namespace BuildingBlocks.Auditing;

/// <summary>
/// One audit record: who did what, when. Written by the MediatR audit
/// pipeline behaviour in each service that has a database, so every command
/// and query is traceable (a regulatory must-have in banking).
/// </summary>
public sealed class AuditEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? UserId { get; set; }
    public string Action { get; set; } = string.Empty;   // e.g. TransferCommand
    public string? CorrelationId { get; set; }
    public bool Succeeded { get; set; }
    public string? Error { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
