using BuildingBlocks.Auditing;
using Microsoft.EntityFrameworkCore;
using Transaction.API.Domain;

namespace Transaction.API.Data;

public sealed class TransactionDbContext(DbContextOptions<TransactionDbContext> options)
    : DbContext(options)
{
    public DbSet<BankTransaction> Transactions => Set<BankTransaction>();
    public DbSet<OtpCode> OtpCodes => Set<OtpCode>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BankTransaction>(e =>
        {
            e.HasKey(t => t.Id);
            e.HasIndex(t => t.AccountId);
            e.Property(t => t.Amount).HasPrecision(18, 2);
            e.Property(t => t.BalanceAfter).HasPrecision(18, 2);
        });
        modelBuilder.Entity<OtpCode>(e =>
        {
            e.HasKey(o => o.Id);
            e.HasIndex(o => o.UserId);
        });
        modelBuilder.Entity<AuditEntry>(e =>
        {
            e.HasKey(a => a.Id);
            e.HasIndex(a => a.UserId);
            e.HasIndex(a => a.CreatedAtUtc);
        });
    }
}
