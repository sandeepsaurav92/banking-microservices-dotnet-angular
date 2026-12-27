namespace Identity.API.Domain;

/// <summary>Application user. Password is stored only as a BCrypt hash.</summary>
public sealed class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    /// <summary>Mobile number for SMS alerts (captured at registration).</summary>
    public string? PhoneNumber { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    /// <summary>"Customer" or "Admin" - used for role-based authorization.</summary>
    public string Role { get; set; } = "Customer";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
