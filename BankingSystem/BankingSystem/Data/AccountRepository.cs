using BankingSystem.Models;
using BankingSystem.Services;
using Microsoft.Data.Sqlite;

namespace BankingSystem.Data;

public interface IAccountRepository
{
    Account CreateAccount(string type, string password, decimal initialDeposit);
    List<AccountSummary> GetAll(string? search = null);
    void SetActive(int accountId, bool active);
    void UnlockUser(int userId);
}

public class AccountRepository : IAccountRepository
{
    public Account CreateAccount(string type, string password, decimal initialDeposit)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            throw new ArgumentException("Password must be at least 6 characters.");
        if (initialDeposit < 0)
            throw new ArgumentException("The initial deposit cannot be negative.");

        Account account = AccountCreators.Create(type);   // Factory Method

        if (account is SavingsAccount && initialDeposit < SavingsAccount.MinBalance)
            throw new ArgumentException(
                $"A savings account must start with at least {SavingsAccount.MinBalance}.");

        if (initialDeposit > 0)
            account.Deposit(initialDeposit);

        using var conn = DatabaseHelper.GetConnection();
        using var tx = conn.BeginTransaction(); // All steps succeed or all fail

        // Unique 10-digit account number
        string number;
        do
        {
            number = Random.Shared.NextInt64(1_000_000_000, 10_000_000_000).ToString();
        }
        while (UsernameExists(conn, tx, number));

        long userId;
        using (var cmd = new SqliteCommand(
            "INSERT INTO Users (Username, PasswordHash, Role) VALUES (@u, @p, 'Customer'); " +
            "SELECT last_insert_rowid();", conn, tx))
        {
            cmd.Parameters.AddWithValue("@u", number);
            cmd.Parameters.AddWithValue("@p", BCrypt.Net.BCrypt.HashPassword(password));
            userId = (long)cmd.ExecuteScalar()!;
        }

        long accountId;
        using (var cmd = new SqliteCommand(
            "INSERT INTO Accounts (AccountNumber, UserId, Type, Balance, IsActive) " +
            "VALUES (@n, @uid, @t, @b, 1); SELECT last_insert_rowid();", conn, tx))
        {
            cmd.Parameters.AddWithValue("@n", number);
            cmd.Parameters.AddWithValue("@uid", userId);
            cmd.Parameters.AddWithValue("@t", account.Type);
            cmd.Parameters.AddWithValue("@b", (double)account.Balance);
            accountId = (long)cmd.ExecuteScalar()!;
        }

        if (initialDeposit > 0)
        {
            using var cmd = new SqliteCommand(
                "INSERT INTO Transactions (AccountId, Type, Amount, Date) " +
                "VALUES (@a, 'Deposit', @amt, @d)", conn, tx);
            cmd.Parameters.AddWithValue("@a", accountId);
            cmd.Parameters.AddWithValue("@amt", (double)initialDeposit);
            cmd.Parameters.AddWithValue("@d", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            cmd.ExecuteNonQuery();
        }

        tx.Commit();

        account.Id = (int)accountId;
        account.UserId = (int)userId;
        account.AccountNumber = number;
        return account;
    }

    public List<AccountSummary> GetAll(string? search = null)
    {
        var list = new List<AccountSummary>();
        using var conn = DatabaseHelper.GetConnection();

        string sql = @"SELECT a.Id, a.UserId, a.AccountNumber, a.Type, a.Balance, a.IsActive, u.FailedAttempts
                       FROM Accounts a JOIN Users u ON u.Id = a.UserId";
        bool hasSearch = !string.IsNullOrWhiteSpace(search);
        if (hasSearch) sql += " WHERE a.AccountNumber LIKE @s";
        sql += " ORDER BY a.Id DESC";

        using var cmd = new SqliteCommand(sql, conn);
        if (hasSearch) cmd.Parameters.AddWithValue("@s", "%" + search!.Trim() + "%");

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            int failed = reader.GetInt32(6);
            list.Add(new AccountSummary
            {
                Id = reader.GetInt32(0),
                UserId = reader.GetInt32(1),
                AccountNumber = reader.GetString(2),
                Type = reader.GetString(3),
                Balance = (decimal)reader.GetDouble(4),
                Status = reader.GetInt32(5) == 1 ? "Active" : "Frozen",
                FailedAttempts = failed,
                LoginStatus = failed >= AuthService.MaxAttempts ? "Locked" : "OK"
            });
        }
        return list;
    }

    public void SetActive(int accountId, bool active)
    {
        using var conn = DatabaseHelper.GetConnection();
        using var cmd = new SqliteCommand("UPDATE Accounts SET IsActive = @a WHERE Id = @id", conn);
        cmd.Parameters.AddWithValue("@a", active ? 1 : 0);
        cmd.Parameters.AddWithValue("@id", accountId);
        cmd.ExecuteNonQuery();
    }

    public void UnlockUser(int userId)
    {
        using var conn = DatabaseHelper.GetConnection();
        using var cmd = new SqliteCommand("UPDATE Users SET FailedAttempts = 0 WHERE Id = @id", conn);
        cmd.Parameters.AddWithValue("@id", userId);
        cmd.ExecuteNonQuery();
    }

    private static bool UsernameExists(SqliteConnection conn, SqliteTransaction tx, string username)
    {
        using var cmd = new SqliteCommand("SELECT COUNT(*) FROM Users WHERE Username = @u", conn, tx);
        cmd.Parameters.AddWithValue("@u", username);
        return (long)cmd.ExecuteScalar()! > 0;
    }
}
