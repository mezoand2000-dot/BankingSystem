using BankingSystem.Data;
using BankingSystem.Models;
using BankingSystem.Services;
using Microsoft.Data.Sqlite;
using Xunit;

namespace BankingSystem.Tests;

// Integration tests: real SQLite file (bank.db in the test output folder).
// Every test creates its own new accounts, so tests do not depend on each other.
public class BankingFlowTests
{
    private readonly AccountRepository _repo = new();
    private readonly TransactionService _service = new();

    public BankingFlowTests()
    {
        DatabaseHelper.Initialize();
    }

    // ----- Creating accounts -----
    [Fact]
    public void CreateAccount_Savings_BelowMinimum_Throws()
        => Assert.Throws<ArgumentException>(() => _repo.CreateAccount("Savings", "secret1", 50));

    [Fact]
    public void CreateAccount_ShortPassword_Throws()
        => Assert.Throws<ArgumentException>(() => _repo.CreateAccount("Current", "123", 0));

    [Fact]
    public void CreateAccount_NegativeDeposit_Throws()
        => Assert.Throws<ArgumentException>(() => _repo.CreateAccount("Current", "secret1", -1));

    [Fact]
    public void CreateAccount_GivesTenDigitNumberAndSavesBalance()
    {
        var acc = _repo.CreateAccount("Savings", "secret1", 500);

        Assert.Equal(10, acc.AccountNumber.Length);
        Assert.All(acc.AccountNumber, ch => Assert.True(char.IsDigit(ch)));
        Assert.Equal(500, _service.GetAccountByUserId(acc.UserId).Balance);
    }

    [Fact]
    public void CreateAccount_StoresBCryptHash_NotThePassword()
    {
        var acc = _repo.CreateAccount("Current", "secret1", 0);

        using var conn = DatabaseHelper.GetConnection();
        using var cmd = new SqliteCommand("SELECT PasswordHash FROM Users WHERE Id = @id", conn);
        cmd.Parameters.AddWithValue("@id", acc.UserId);
        string stored = (string)cmd.ExecuteScalar()!;

        Assert.NotEqual("secret1", stored);
        Assert.True(BCrypt.Net.BCrypt.Verify("secret1", stored));
    }

    // ----- Deposit and withdraw -----
    [Fact]
    public void DepositThenWithdraw_UpdatesBalanceAndHistory()
    {
        var acc = _repo.CreateAccount("Current", "secret1", 0);

        _service.Deposit(acc.Id, 300);
        _service.Withdraw(acc.Id, 100);

        Assert.Equal(200, _service.GetAccountByUserId(acc.UserId).Balance);
        Assert.Equal(2, _service.GetHistory(acc.Id).Count);
    }

    [Fact]
    public void Deposit_OnFrozenAccount_Throws()
    {
        var acc = _repo.CreateAccount("Current", "secret1", 0);
        _repo.SetActive(acc.Id, false);

        Assert.Throws<AccountFrozenException>(() => _service.Deposit(acc.Id, 10));
    }

    [Fact]
    public void Withdraw_AfterReactivation_Works()
    {
        var acc = _repo.CreateAccount("Current", "secret1", 500);
        _repo.SetActive(acc.Id, false);
        _repo.SetActive(acc.Id, true);

        _service.Withdraw(acc.Id, 100);
        Assert.Equal(400, _service.GetAccountByUserId(acc.UserId).Balance);
    }

    // ----- Daily limit 5000 -----
    [Fact]
    public void Withdraw_DailyLimit_AllowsExactlyFiveThousandThenStops()
    {
        var acc = _repo.CreateAccount("Current", "secret1", 20000);

        _service.Withdraw(acc.Id, 5000);                       // exactly the limit
        Assert.Throws<InvalidOperationException>(() => _service.Withdraw(acc.Id, 1));

        Assert.Equal(15000, _service.GetAccountByUserId(acc.UserId).Balance);
    }

    // ----- Transfer -----
    [Fact]
    public void Transfer_MovesMoneyBetweenAccounts()
    {
        var a = _repo.CreateAccount("Current", "secret1", 1000);
        var b = _repo.CreateAccount("Current", "secret1", 0);

        _service.Transfer(a.Id, b.AccountNumber, 250);

        Assert.Equal(750, _service.GetAccountByUserId(a.UserId).Balance);
        Assert.Equal(250, _service.GetAccountByUserId(b.UserId).Balance);
    }

    [Fact]
    public void Transfer_ToSameAccount_Throws()
    {
        var a = _repo.CreateAccount("Current", "secret1", 1000);
        Assert.Throws<ArgumentException>(() => _service.Transfer(a.Id, a.AccountNumber, 10));
    }

    [Fact]
    public void Transfer_ToUnknownAccount_Throws()
    {
        var a = _repo.CreateAccount("Current", "secret1", 1000);
        Assert.Throws<ArgumentException>(() => _service.Transfer(a.Id, "0000000000", 10));
    }

    [Fact]
    public void Transfer_Failure_LeavesBothBalancesUnchanged()
    {
        var a = _repo.CreateAccount("Savings", "secret1", 500);
        var b = _repo.CreateAccount("Current", "secret1", 0);

        // Savings minimum balance rule rejects this transfer
        Assert.Throws<InsufficientFundsException>(() => _service.Transfer(a.Id, b.AccountNumber, 450));

        Assert.Equal(500, _service.GetAccountByUserId(a.UserId).Balance);
        Assert.Equal(0, _service.GetAccountByUserId(b.UserId).Balance);
    }

    [Fact]
    public void Transfer_ToFrozenAccount_IsRefusedAndSenderKeepsMoney()
    {
        var a = _repo.CreateAccount("Current", "secret1", 1000);
        var b = _repo.CreateAccount("Current", "secret1", 0);
        _repo.SetActive(b.Id, false);

        Assert.Throws<AccountFrozenException>(() => _service.Transfer(a.Id, b.AccountNumber, 100));
        Assert.Equal(1000, _service.GetAccountByUserId(a.UserId).Balance);
    }

    // ----- Admin search -----
    [Fact]
    public void Search_FindsAccountByNumber()
    {
        var a = _repo.CreateAccount("Current", "secret1", 0);
        var found = _repo.GetAll(a.AccountNumber);

        Assert.Contains(found, x => x.AccountNumber == a.AccountNumber);
    }
}
