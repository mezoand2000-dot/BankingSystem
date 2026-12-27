using BankingSystem.Models;
using BankingSystem.Services;
using Xunit;

namespace BankingSystem.Tests;

// Unit tests: no database, only the classes in Models
public class AccountTests
{
    private static Account Make(string type, decimal balance, bool active = true)
    {
        Account acc = AccountCreators.Create(type);
        acc.LoadBalance(balance);
        acc.IsActive = active;
        return acc;
    }

    // ----- Deposit -----
    [Fact]
    public void Deposit_PositiveAmount_IncreasesBalance()
    {
        var acc = Make("Current", 100);
        acc.Deposit(50);
        Assert.Equal(150, acc.Balance);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Deposit_ZeroOrNegative_Throws(decimal amount)
    {
        var acc = Make("Current", 100);
        Assert.Throws<ArgumentException>(() => acc.Deposit(amount));
        Assert.Equal(100, acc.Balance);
    }

    [Fact]
    public void Deposit_FrozenAccount_Throws()
    {
        var acc = Make("Savings", 500, active: false);
        Assert.Throws<AccountFrozenException>(() => acc.Deposit(10));
    }

    // ----- Withdraw: common rules -----
    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Withdraw_ZeroOrNegative_Throws(decimal amount)
    {
        var acc = Make("Current", 500);
        Assert.Throws<ArgumentException>(() => acc.Withdraw(amount));
        Assert.Equal(500, acc.Balance);
    }

    [Fact]
    public void Withdraw_FrozenAccount_Throws()
    {
        var acc = Make("Current", 500, active: false);
        Assert.Throws<AccountFrozenException>(() => acc.Withdraw(10));
    }

    // ----- Savings: minimum balance 100 -----
    [Fact]
    public void Savings_WithdrawDownToMinimumBalance_IsAllowed()
    {
        var acc = Make("Savings", 500);
        acc.Withdraw(400);
        Assert.Equal(100, acc.Balance);
    }

    [Fact]
    public void Savings_WithdrawBelowMinimumBalance_Throws()
    {
        var acc = Make("Savings", 500);
        Assert.Throws<InsufficientFundsException>(() => acc.Withdraw(401));
        Assert.Equal(500, acc.Balance);
    }

    // ----- Current: overdraft 1000 -----
    [Fact]
    public void Current_WithdrawUpToOverdraftLimit_IsAllowed()
    {
        var acc = Make("Current", 200);
        acc.Withdraw(1200);
        Assert.Equal(-1000, acc.Balance);
    }

    [Fact]
    public void Current_WithdrawOverOverdraftLimit_Throws()
    {
        var acc = Make("Current", 200);
        Assert.Throws<InsufficientFundsException>(() => acc.Withdraw(1201));
        Assert.Equal(200, acc.Balance);
    }

    // ----- Factory Method -----
    [Fact]
    public void Factory_Savings_ReturnsSavingsAccount()
        => Assert.IsType<SavingsAccount>(AccountCreators.Create("Savings"));

    [Fact]
    public void Factory_Current_ReturnsCurrentAccount()
        => Assert.IsType<CurrentAccount>(AccountCreators.Create("Current"));

    [Fact]
    public void Factory_UnknownType_Throws()
        => Assert.Throws<ArgumentException>(() => AccountCreators.Create("Gold"));

    // ----- Singleton -----
    [Fact]
    public void Session_ReturnsTheSameInstance()
        => Assert.Same(Session.Instance, Session.Instance);
}
