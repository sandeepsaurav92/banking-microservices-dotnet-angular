using Account.API.Application;
using Account.API.Application.Commands;
using Account.API.Domain;
using Transaction.API.Application.Commands;
using Xunit;

namespace Banking.UnitTests;

/// <summary>FluentValidation rules for CQRS commands.</summary>
public class ValidatorTests
{
    [Fact]
    public void CreateAccount_NegativeOpeningBalance_IsInvalid()
    {
        var result = new CreateAccountValidator().Validate(
            new CreateAccountCommand(Guid.NewGuid(), AccountType.Savings, -100));
        Assert.False(result.IsValid);
    }

    [Fact]
    public void CreateAccount_Valid_IsValid()
    {
        var result = new CreateAccountValidator().Validate(
            new CreateAccountCommand(Guid.NewGuid(), AccountType.Savings, 1000));
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Transfer_SameAccount_IsInvalid()
    {
        var id = Guid.NewGuid();
        var result = new TransferValidator().Validate(new TransferCommand(
            id, id, Guid.NewGuid(), 100, null, "a@b.com", null));
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Deposit_ZeroAmount_IsInvalid()
    {
        var result = new DepositValidator().Validate(new DepositCommand(
            Guid.NewGuid(), Guid.NewGuid(), 0, null, "a@b.com", null));
        Assert.False(result.IsValid);
    }

    [Fact]
    public void AddBeneficiary_EmptyName_IsInvalid()
    {
        var result = new AddBeneficiaryValidator().Validate(
            new AddBeneficiaryCommand(Guid.NewGuid(), "", Guid.NewGuid()));
        Assert.False(result.IsValid);
    }
}
