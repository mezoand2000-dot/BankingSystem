namespace BankingSystem.Models;

// One row of the admin accounts grid
public class AccountSummary
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string AccountNumber { get; set; } = "";
    public string Type { get; set; } = "";
    public decimal Balance { get; set; }
    public string Status { get; set; } = "";       // Active / Frozen
    public int FailedAttempts { get; set; }
    public string LoginStatus { get; set; } = "";  // OK / Locked
}