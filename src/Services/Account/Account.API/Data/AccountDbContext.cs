using Account.API.Domain;
using Microsoft.EntityFrameworkCore;

namespace Account.API.Data;

public sealed class AccountDbContext(DbContextOptions<AccountDbContext> options)
    : DbContext(options)
{
    public DbSet<BankAccount> Accounts => Set<BankAccount>();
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
    }
}
