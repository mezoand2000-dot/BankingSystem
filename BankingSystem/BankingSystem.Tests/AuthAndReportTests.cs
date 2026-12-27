using BankingSystem.Data;
using BankingSystem.Models;
using BankingSystem.Services;
using Xunit;

namespace BankingSystem.Tests;

// Integration tests for login, lock-out, password change and the admin report.
public class AuthAndReportTests
{
    private readonly AccountRepository _repo = new();
    private readonly AuthService _auth = new();
    private readonly ReportService _report = new();

    public AuthAndReportTests()
    {
        DatabaseHelper.Initialize();
    }

    // ----- Login -----
    [Fact]
    public void Login_CorrectPassword_ReturnsCustomerUser()
    {
        var acc = _repo.CreateAccount("Current", "secret1", 0);

        User user = _auth.Login(acc.AccountNumber, "secret1");

        Assert.Equal(acc.UserId, user.Id);
        Assert.Equal("Customer", user.Role);
    }

    [Fact]
    public void Login_DefaultAdmin_Works()
    {
        User admin = _auth.Login("admin", "Admin@123");
        Assert.Equal("Admin", admin.Role);
    }

    [Theory]
    [InlineData("", "secret1")]
    [InlineData("1234567890", "")]
    [InlineData("   ", "   ")]
    public void Login_EmptyFields_Throws(string user, string pass)
        => Assert.Throws<ArgumentException>(() => _auth.Login(user, pass));

    [Fact]
    public void Login_UnknownAccount_GivesSameMessageAsWrongPassword()
    {
        var acc = _repo.CreateAccount("Current", "secret1", 0);

        var unknown = Assert.Throws<UnauthorizedAccessException>(() => _auth.Login("0000000000", "whatever1"));
        var wrongPw = Assert.Throws<UnauthorizedAccessException>(() => _auth.Login(acc.AccountNumber, "wrong-pass"));

        Assert.Equal(unknown.Message, wrongPw.Message);   // no hint whether the account exists
    }

    // ----- Lock-out (extended FSM: FailedAttempts counter) -----
    [Fact]
    public void Login_ThreeWrongPasswords_LocksTheLogin_EvenWithTheRightPassword()
    {
        var acc = _repo.CreateAccount("Current", "secret1", 0);

        Assert.Throws<UnauthorizedAccessException>(() => _auth.Login(acc.AccountNumber, "bad-1"));
        Assert.Throws<UnauthorizedAccessException>(() => _auth.Login(acc.AccountNumber, "bad-2"));
        Assert.Throws<AccountLockedException>(() => _auth.Login(acc.AccountNumber, "bad-3"));

        Assert.Throws<AccountLockedException>(() => _auth.Login(acc.AccountNumber, "secret1"));
    }

    [Fact]
    public void Login_AfterAdminUnlock_Works()
    {
        var acc = _repo.CreateAccount("Current", "secret1", 0);
        for (int i = 0; i < AuthService.MaxAttempts; i++)
            try { _auth.Login(acc.AccountNumber, "bad-pass"); } catch (Exception) { }

        _repo.UnlockUser(acc.UserId);

        Assert.Equal(acc.UserId, _auth.Login(acc.AccountNumber, "secret1").Id);
    }

    [Fact]
    public void Login_Success_ResetsTheFailedAttemptCounter()
    {
        var acc = _repo.CreateAccount("Current", "secret1", 0);

        Assert.Throws<UnauthorizedAccessException>(() => _auth.Login(acc.AccountNumber, "bad-1"));
        Assert.Throws<UnauthorizedAccessException>(() => _auth.Login(acc.AccountNumber, "bad-2"));
        _auth.Login(acc.AccountNumber, "secret1");                       // success -> counter back to 0

        // two more wrong attempts must NOT lock the login (counter started again from 0)
        Assert.Throws<UnauthorizedAccessException>(() => _auth.Login(acc.AccountNumber, "bad-3"));
        Assert.Throws<UnauthorizedAccessException>(() => _auth.Login(acc.AccountNumber, "bad-4"));
    }

    [Fact]
    public void Admin_Search_ShowsLockedStatus()
    {
        var acc = _repo.CreateAccount("Current", "secret1", 0);
        for (int i = 0; i < AuthService.MaxAttempts; i++)
            try { _auth.Login(acc.AccountNumber, "bad-pass"); } catch (Exception) { }

        var row = _repo.GetAll(acc.AccountNumber).Single(x => x.AccountNumber == acc.AccountNumber);
        Assert.Equal("Locked", row.LoginStatus);
    }

    // ----- Change password -----
    [Fact]
    public void ChangePassword_ValidRequest_NewPasswordWorksOldDoesNot()
    {
        var acc = _repo.CreateAccount("Current", "secret1", 0);

        _auth.ChangePassword(acc.UserId, "secret1", "newSecret2");

        Assert.Equal(acc.UserId, _auth.Login(acc.AccountNumber, "newSecret2").Id);
        Assert.Throws<UnauthorizedAccessException>(() => _auth.Login(acc.AccountNumber, "secret1"));
    }

    [Fact]
    public void ChangePassword_WrongOldPassword_Throws()
    {
        var acc = _repo.CreateAccount("Current", "secret1", 0);
        Assert.Throws<UnauthorizedAccessException>(() => _auth.ChangePassword(acc.UserId, "not-it", "newSecret2"));
    }

    [Fact]
    public void ChangePassword_ShortNewPassword_Throws()
    {
        var acc = _repo.CreateAccount("Current", "secret1", 0);
        Assert.Throws<ArgumentException>(() => _auth.ChangePassword(acc.UserId, "secret1", "123"));
    }

    [Fact]
    public void ChangePassword_SameAsOld_Throws()
    {
        var acc = _repo.CreateAccount("Current", "secret1", 0);
        Assert.Throws<ArgumentException>(() => _auth.ChangePassword(acc.UserId, "secret1", "secret1"));
    }

    // ----- Reports -----
    [Fact]
    public void Report_CountsNewAccountBalanceAndTodaysTransaction()
    {
        var before = _report.GetSummary();

        _repo.CreateAccount("Savings", "secret1", 500);   // 1 account + 1 deposit of 500

        var after = _report.GetSummary();
        Assert.Equal(before.TotalAccounts + 1, after.TotalAccounts);
        Assert.Equal(before.TotalBalance + 500, after.TotalBalance);
        Assert.Equal(before.TransactionsToday + 1, after.TransactionsToday);
        Assert.Equal(after.TotalAccounts, after.ActiveAccounts + after.FrozenAccounts);
    }

    [Fact]
    public void Report_FrozenAccount_IsCountedAsFrozen()
    {
        var acc = _repo.CreateAccount("Current", "secret1", 0);
        var before = _report.GetSummary();

        _repo.SetActive(acc.Id, false);

        var after = _report.GetSummary();
        Assert.Equal(before.FrozenAccounts + 1, after.FrozenAccounts);
    }

    [Fact]
    public void Report_RecentTransactions_ReturnsAtMostRequestedCount()
    {
        var acc = _repo.CreateAccount("Current", "secret1", 100);
        new TransactionService().Deposit(acc.Id, 10);

        var list = _report.GetRecentTransactions(count: 2);

        Assert.True(list.Count <= 2);
        Assert.Equal("Deposit", list[0].Type);   // newest first
    }
}
