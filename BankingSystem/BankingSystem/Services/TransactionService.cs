using BankingSystem.Data;
using BankingSystem.Models;
using Microsoft.Data.Sqlite;

namespace BankingSystem.Services;

// Facade: the forms call one method (for example Transfer) and this class
// hides loading accounts, applying the rules, the daily limit and the SQL transaction.
public class TransactionService
{
    public const decimal DailyWithdrawLimit = 5000;

    // ---------- Read ----------
    public Account GetAccountByUserId(int userId)
    {
        using var conn = DatabaseHelper.GetConnection();
        return LoadAccount(conn, null, "UserId = @v", userId)
               ?? throw new InvalidOperationException("No account was found for this user.");
    }

    public List<TransactionView> GetHistory(int accountId)
    {
        var list = new List<TransactionView>();
        using var conn = DatabaseHelper.GetConnection();

        const string sql = @"
            SELECT t.Date, t.Type, t.Amount, t.AccountId, a1.AccountNumber, a2.AccountNumber
            FROM Transactions t
            JOIN Accounts a1 ON a1.Id = t.AccountId
            LEFT JOIN Accounts a2 ON a2.Id = t.TargetAccountId
            WHERE t.AccountId = @id OR t.TargetAccountId = @id
            ORDER BY t.Id DESC";

        using var cmd = new SqliteCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", accountId);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            string type = r.GetString(1);
            decimal amount = (decimal)r.GetDouble(2);
            int ownerId = r.GetInt32(3);
            string other = "";

            if (type == "Transfer")
            {
                if (ownerId == accountId)
                {
                    type = "Transfer Out";
                    amount = -amount;
                    other = r.IsDBNull(5) ? "" : r.GetString(5);
                }
                else
                {
                    type = "Transfer In";
                    other = r.GetString(4);
                }
            }
            else if (type == "Withdraw")
            {
                amount = -amount;
            }

            list.Add(new TransactionView
            {
                Date = r.GetString(0),
                Type = type,
                Amount = amount,
                OtherAccount = other
            });
        }
        return list;
    }

    // ---------- Operations ----------
    public void Deposit(int accountId, decimal amount)
    {
        using var conn = DatabaseHelper.GetConnection();
        using var tx = conn.BeginTransaction();

        var acc = LoadAccount(conn, tx, "Id = @v", accountId)
                  ?? throw new InvalidOperationException("Account not found.");

        acc.Deposit(amount);               // Business rules live inside the class
        SaveBalance(conn, tx, acc);
        AddTransaction(conn, tx, acc.Id, "Deposit", amount, null);

        tx.Commit();
    }

    public void Withdraw(int accountId, decimal amount)
    {
        using var conn = DatabaseHelper.GetConnection();
        using var tx = conn.BeginTransaction();

        var acc = LoadAccount(conn, tx, "Id = @v", accountId)
                  ?? throw new InvalidOperationException("Account not found.");

        acc.Withdraw(amount);              // Each account type applies its own rule
        CheckDailyLimit(conn, tx, acc.Id, amount);
        SaveBalance(conn, tx, acc);
        AddTransaction(conn, tx, acc.Id, "Withdraw", amount, null);

        tx.Commit();
    }

    public void Transfer(int fromAccountId, string targetAccountNumber, decimal amount)
    {
        if (string.IsNullOrWhiteSpace(targetAccountNumber))
            throw new ArgumentException("Please enter the destination account number.");

        using var conn = DatabaseHelper.GetConnection();
        using var tx = conn.BeginTransaction();   // All steps succeed or all fail

        var from = LoadAccount(conn, tx, "Id = @v", fromAccountId)
                   ?? throw new InvalidOperationException("Account not found.");
        var to = LoadAccount(conn, tx, "AccountNumber = @v", targetAccountNumber.Trim())
                 ?? throw new ArgumentException("The destination account number does not exist.");

        if (to.Id == from.Id)
            throw new ArgumentException("You cannot transfer to the same account.");

        from.Withdraw(amount);
        CheckDailyLimit(conn, tx, from.Id, amount);
        to.Deposit(amount);

        SaveBalance(conn, tx, from);
        SaveBalance(conn, tx, to);
        AddTransaction(conn, tx, from.Id, "Transfer", amount, to.Id);

        tx.Commit();
    }

    // ---------- Helpers ----------
    private static Account? LoadAccount(SqliteConnection conn, SqliteTransaction? tx, string where, object value)
    {
        using var cmd = new SqliteCommand(
            "SELECT Id, AccountNumber, UserId, Type, Balance, IsActive FROM Accounts WHERE " + where, conn, tx);
        cmd.Parameters.AddWithValue("@v", value);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;

        Account acc = AccountCreators.Create(r.GetString(3));   // Factory Method

        acc.Id = r.GetInt32(0);
        acc.AccountNumber = r.GetString(1);
        acc.UserId = r.GetInt32(2);
        acc.LoadBalance((decimal)r.GetDouble(4));
        acc.IsActive = r.GetInt32(5) == 1;
        return acc;
    }

    private static void SaveBalance(SqliteConnection conn, SqliteTransaction tx, Account acc)
    {
        using var cmd = new SqliteCommand("UPDATE Accounts SET Balance = @b WHERE Id = @id", conn, tx);
        cmd.Parameters.AddWithValue("@b", (double)acc.Balance);
        cmd.Parameters.AddWithValue("@id", acc.Id);
        cmd.ExecuteNonQuery();
    }

    private static void AddTransaction(SqliteConnection conn, SqliteTransaction tx,
        int accountId, string type, decimal amount, int? targetId)
    {
        using var cmd = new SqliteCommand(
            "INSERT INTO Transactions (AccountId, Type, Amount, Date, TargetAccountId) " +
            "VALUES (@a, @t, @amt, @d, @target)", conn, tx);
        cmd.Parameters.AddWithValue("@a", accountId);
        cmd.Parameters.AddWithValue("@t", type);
        cmd.Parameters.AddWithValue("@amt", (double)amount);
        cmd.Parameters.AddWithValue("@d", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        cmd.Parameters.AddWithValue("@target", targetId.HasValue ? targetId.Value : DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    // Today's withdrawals + outgoing transfers must not exceed the daily limit
    private static void CheckDailyLimit(SqliteConnection conn, SqliteTransaction tx, int accountId, decimal amount)
    {
        using var cmd = new SqliteCommand(
            "SELECT COALESCE(SUM(Amount), 0) FROM Transactions " +
            "WHERE AccountId = @id AND Type IN ('Withdraw', 'Transfer') AND substr(Date, 1, 10) = @today",
            conn, tx);
        cmd.Parameters.AddWithValue("@id", accountId);
        cmd.Parameters.AddWithValue("@today", DateTime.Now.ToString("yyyy-MM-dd"));

        decimal todayTotal = Convert.ToDecimal(cmd.ExecuteScalar());
        if (todayTotal + amount > DailyWithdrawLimit)
        {
            decimal left = Math.Max(0, DailyWithdrawLimit - todayTotal);
            throw new InvalidOperationException(
                $"Daily withdrawal limit ({DailyWithdrawLimit:N0}) exceeded. Remaining today: {left:N2}");
        }
    }
}
