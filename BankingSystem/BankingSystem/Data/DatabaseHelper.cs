using Microsoft.Data.Sqlite;

namespace BankingSystem.Data;

public static class DatabaseHelper
{
    private const string ConnectionString = "Data Source=bank.db";

    public static SqliteConnection GetConnection()
    {
        var conn = new SqliteConnection(ConnectionString);
        conn.Open();
        using var pragma = new SqliteCommand("PRAGMA foreign_keys = ON;", conn);
        pragma.ExecuteNonQuery();
        return conn;
    }

    public static void Initialize()
    {
        using var conn = GetConnection();
        string sql = @"
            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Username TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL,
                Role TEXT NOT NULL,
                FailedAttempts INTEGER NOT NULL DEFAULT 0
            );

            CREATE TABLE IF NOT EXISTS Accounts (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                AccountNumber TEXT NOT NULL UNIQUE,
                UserId INTEGER NOT NULL,
                Type TEXT NOT NULL,
                Balance REAL NOT NULL DEFAULT 0,
                IsActive INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (UserId) REFERENCES Users(Id)
            );

            CREATE TABLE IF NOT EXISTS Transactions (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                AccountId INTEGER NOT NULL,
                Type TEXT NOT NULL,
                Amount REAL NOT NULL,
                Date TEXT NOT NULL,
                TargetAccountId INTEGER,
                FOREIGN KEY (AccountId) REFERENCES Accounts(Id)
            );";
        using var cmd = new SqliteCommand(sql, conn);
        cmd.ExecuteNonQuery();

        SeedAdmin(conn);
    }

    // Creates the default admin only the first time
    private static void SeedAdmin(SqliteConnection conn)
    {
        using var check = new SqliteCommand("SELECT COUNT(*) FROM Users WHERE Role = 'Admin'", conn);
        if ((long)check.ExecuteScalar()! > 0) return;

        using var cmd = new SqliteCommand(
            "INSERT INTO Users (Username, PasswordHash, Role) VALUES (@u, @p, 'Admin')", conn);
        cmd.Parameters.AddWithValue("@u", "admin");
        cmd.Parameters.AddWithValue("@p", BCrypt.Net.BCrypt.HashPassword("Admin@123"));
        cmd.ExecuteNonQuery();
    }
}