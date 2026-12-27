using BankingSystem.Data;
using BankingSystem.Models;
using Microsoft.Data.Sqlite;

namespace BankingSystem.Services;

public class ReportService
{
    public ReportSummary GetSummary()
    {
        using var conn = DatabaseHelper.GetConnection();
        var summary = new ReportSummary();

        using (var cmd = new SqliteCommand(
            "SELECT COUNT(*), COALESCE(SUM(IsActive), 0), COALESCE(SUM(Balance), 0) FROM Accounts", conn))
        using (var r = cmd.ExecuteReader())
        {
            if (r.Read())
            {
                summary.TotalAccounts = Convert.ToInt32(r.GetValue(0));
                summary.ActiveAccounts = Convert.ToInt32(r.GetValue(1));
                summary.FrozenAccounts = summary.TotalAccounts - summary.ActiveAccounts;
                summary.TotalBalance = Convert.ToDecimal(r.GetValue(2));
            }
        }

        using (var cmd = new SqliteCommand(
            "SELECT COUNT(*) FROM Transactions WHERE substr(Date, 1, 10) = @today", conn))
        {
            cmd.Parameters.AddWithValue("@today", DateTime.Now.ToString("yyyy-MM-dd"));
            summary.TransactionsToday = Convert.ToInt32(cmd.ExecuteScalar());
        }

        return summary;
    }

    public List<RecentTransaction> GetRecentTransactions(int count = 25)
    {
        var list = new List<RecentTransaction>();
        using var conn = DatabaseHelper.GetConnection();

        const string sql = @"
            SELECT t.Date, t.Type, a1.AccountNumber, t.Amount, a2.AccountNumber
            FROM Transactions t
            JOIN Accounts a1 ON a1.Id = t.AccountId
            LEFT JOIN Accounts a2 ON a2.Id = t.TargetAccountId
            ORDER BY t.Id DESC
            LIMIT @count";

        using var cmd = new SqliteCommand(sql, conn);
        cmd.Parameters.AddWithValue("@count", count);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new RecentTransaction
            {
                Date = r.GetString(0),
                Type = r.GetString(1),
                Account = r.GetString(2),
                Amount = Convert.ToDecimal(r.GetValue(3)),
                TargetAccount = r.IsDBNull(4) ? "" : r.GetString(4)
            });
        }
        return list;
    }
}