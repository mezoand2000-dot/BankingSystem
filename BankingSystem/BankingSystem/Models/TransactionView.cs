namespace BankingSystem.Models;

// One row of the customer transaction history grid
public class TransactionView
{
    public string Date { get; set; } = "";
    public string Type { get; set; } = "";
    public decimal Amount { get; set; }      // positive = money in, negative = money out
    public string OtherAccount { get; set; } = "";
}