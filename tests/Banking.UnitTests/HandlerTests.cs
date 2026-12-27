using Account.API.Application;
using Account.API.Application.Commands;
using Account.API.Data;
using Account.API.Domain;
using BuildingBlocks.Common;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Banking.UnitTests;

/// <summary>CQRS handler tests against EF Core InMemory.</summary>
public class HandlerTests
{
    private static AccountDbContext NewDb() => new(
        new DbContextOptionsBuilder<AccountDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Fact]
    public async Task CreateAccount_PersistsWithGeneratedNumber()
    {
        await using var db = NewDb();
        var handler = new CreateAccountHandler(db);
        var dto = await handler.Handle(new CreateAccountCommand(
            Guid.NewGuid(), AccountType.Savings, 5000), CancellationToken.None);
        Assert.Equal(5000, dto.Balance);
        Assert.StartsWith("AC", dto.AccountNumber);
        Assert.Equal(1, await db.Accounts.CountAsync());
    }

    [Fact]
    public async Task AddBeneficiary_UnknownDestination_ThrowsNotFound()
    {
        await using var db = NewDb();
        var handler = new AddBeneficiaryHandler(db);
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new AddBeneficiaryCommand(Guid.NewGuid(), "Mom", Guid.NewGuid()),
            CancellationToken.None));
    }

    [Fact]
    public async Task CloseAccount_NonZeroBalance_Throws()
    {
        await using var db = NewDb();
        var owner = Guid.NewGuid();
        var account = new BankAccount
        {
            OwnerUserId = owner, AccountNumber = "AC123", Balance = 100
        };
        db.Accounts.Add(account);
        await db.SaveChangesAsync();
        var cache = new Microsoft.Extensions.Caching.Distributed.MemoryDistributedCache(
            Microsoft.Extensions.Options.Options.Create(
                new Microsoft.Extensions.Caching.Memory.MemoryDistributedCacheOptions()));
        var handler = new CloseAccountHandler(db, cache);
        await Assert.ThrowsAsync<BadRequestException>(() => handler.Handle(
            new CloseAccountCommand(account.Id, owner, false), CancellationToken.None));
    }
}
