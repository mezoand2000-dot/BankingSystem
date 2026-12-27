using BankingSystem.Data;
using BankingSystem.Models;
using Microsoft.Data.Sqlite;

namespace BankingSystem.Services;

public class AuthService
{
    public const int MaxAttempts = 3;
    public const int MinPasswordLength = 6;

    // One message for "unknown account" and "wrong password" so an attacker cannot find out
    // which account numbers exist.
    private const string InvalidCredentials = "Invalid account number or password.";

    public User Login(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("Enter the account number and the password.");

        using var conn = DatabaseHelper.GetConnection();

        // 1) Load the user
        User? user = null;
        using (var cmd = new SqliteCommand(
            "SELECT Id, Username, PasswordHash, Role, FailedAttempts FROM Users WHERE Username = @u", conn))
        {
            cmd.Parameters.AddWithValue("@u", username.Trim());
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                user = new User
                {
                    Id = reader.GetInt32(0),
                    Username = reader.GetString(1),
                    PasswordHash = reader.GetString(2),
                    Role = reader.GetString(3),
                    FailedAttempts = reader.GetInt32(4)
                };
            }
        }

        if (user == null)
            throw new UnauthorizedAccessException(InvalidCredentials);

        // 2) Is the login locked?
        if (user.FailedAttempts >= MaxAttempts)
            throw new AccountLockedException("The login is locked after 3 wrong attempts. Please contact a bank employee.");

        // 3) Check the password
        if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
        {
            user.FailedAttempts++;
            UpdateFailedAttempts(conn, user.Id, user.FailedAttempts);

            if (user.FailedAttempts >= MaxAttempts)
                throw new AccountLockedException("The login has been locked after 3 wrong attempts.");

            throw new UnauthorizedAccessException(InvalidCredentials);
        }

        // 4) Success: reset the counter
        UpdateFailedAttempts(conn, user.Id, 0);
        user.FailedAttempts = 0;
        return user;
    }

    /// <summary>Lets a logged-in user replace the (temporary) password that the bank employee chose.</summary>
    public void ChangePassword(int userId, string oldPassword, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < MinPasswordLength)
            throw new ArgumentException($"The new password must be at least {MinPasswordLength} characters.");
        if (oldPassword == newPassword)
            throw new ArgumentException("The new password must be different from the old one.");

        using var conn = DatabaseHelper.GetConnection();

        string? hash;
        using (var cmd = new SqliteCommand("SELECT PasswordHash FROM Users WHERE Id = @id", conn))
        {
            cmd.Parameters.AddWithValue("@id", userId);
            hash = cmd.ExecuteScalar() as string;
        }

        if (hash == null || !BCrypt.Net.BCrypt.Verify(oldPassword ?? "", hash))
            throw new UnauthorizedAccessException("The old password is not correct.");

        using var update = new SqliteCommand("UPDATE Users SET PasswordHash = @p WHERE Id = @id", conn);
        update.Parameters.AddWithValue("@p", BCrypt.Net.BCrypt.HashPassword(newPassword));
        update.Parameters.AddWithValue("@id", userId);
        update.ExecuteNonQuery();
    }

    private static void UpdateFailedAttempts(SqliteConnection conn, int userId, int value)
    {
        using var cmd = new SqliteCommand(
            "UPDATE Users SET FailedAttempts = @f WHERE Id = @id", conn);
        cmd.Parameters.AddWithValue("@f", value);
        cmd.Parameters.AddWithValue("@id", userId);
        cmd.ExecuteNonQuery();
    }
}
