using Microsoft.EntityFrameworkCore;
using Transaction.API.Domain;

namespace Transaction.API.Data;

public sealed class TransactionDbContext(DbContextOptions<TransactionDbContext> options)
    : DbContext(options)
{
    public DbSet<BankTransaction> Transactions => Set<BankTransaction>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BankTransaction>(e =>
        {
            e.HasKey(t => t.Id);
            e.HasIndex(t => t.AccountId);
            e.Property(t => t.Amount).HasPrecision(18, 2);
            e.Property(t => t.BalanceAfter).HasPrecision(18, 2);
        });
    }
}
