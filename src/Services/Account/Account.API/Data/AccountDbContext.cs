using Account.API.Domain;
using BuildingBlocks.Auditing;
using Microsoft.EntityFrameworkCore;

namespace Account.API.Data;

public sealed class AccountDbContext(DbContextOptions<AccountDbContext> options)
    : DbContext(options)
{
    public DbSet<BankAccount> Accounts => Set<BankAccount>();
    public DbSet<Beneficiary> Beneficiaries => Set<Beneficiary>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BankAccount>(e =>
        {
            e.HasKey(a => a.Id);
            e.HasIndex(a => a.AccountNumber).IsUnique();
            e.HasIndex(a => a.OwnerUserId);
            e.Property(a => a.Balance).HasPrecision(18, 2);
            e.Property(a => a.AccountNumber).HasMaxLength(20);
        });
        modelBuilder.Entity<Beneficiary>(e =>
        {
            e.HasKey(b => b.Id);
            e.HasIndex(b => b.OwnerUserId);
            e.Property(b => b.Name).HasMaxLength(200);
        });
        modelBuilder.Entity<AuditEntry>(e =>
        {
            e.HasKey(a => a.Id);
            e.HasIndex(a => a.UserId);
            e.HasIndex(a => a.CreatedAtUtc);
        });
    }
}
