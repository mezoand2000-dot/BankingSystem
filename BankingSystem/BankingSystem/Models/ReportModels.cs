namespace BankingSystem.Models;

public class ReportSummary
{
    public int TotalAccounts { get; set; }
    public int ActiveAccounts { get; set; }
    public int FrozenAccounts { get; set; }
    public decimal TotalBalance { get; set; }
    public int TransactionsToday { get; set; }
}

public class RecentTransaction
{
    public string Date { get; set; } = "";
    public string Type { get; set; } = "";
    public string Account { get; set; } = "";
    public decimal Amount { get; set; }
    public string TargetAccount { get; set; } = "";
}