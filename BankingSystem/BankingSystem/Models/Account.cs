namespace BankingSystem.Models;

public abstract class Account
{
    public int Id { get; set; }
    public string AccountNumber { get; set; } = "";
    public int UserId { get; set; }
    public decimal Balance { get; protected set; }
    public bool IsActive { get; set; } = true;

    public abstract string Type { get; }

    // Used when loading the balance from the database
    public void LoadBalance(decimal balance) => Balance = balance;

    public virtual void Deposit(decimal amount)
    {
        EnsureActive();
        ValidateAmount(amount);
        Balance += amount;
    }

    // Template method: the steps and their order are fixed here
    public void Withdraw(decimal amount)
    {
        EnsureActive();
        ValidateAmount(amount);
        CheckWithdrawRule(amount);
        Balance -= amount;
    }

    // Hook: each account type decides what is allowed
    protected abstract void CheckWithdrawRule(decimal amount);

    protected void EnsureActive()
    {
        if (!IsActive)
            throw new AccountFrozenException("This account is frozen and cannot be used for transactions.");
    }

    protected static void ValidateAmount(decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Amount must be greater than zero.");
    }
}

public class SavingsAccount : Account
{
    public const decimal MinBalance = 100;
    public override string Type => "Savings";

    protected override void CheckWithdrawRule(decimal amount)
    {
        if (Balance - amount < MinBalance)
            throw new InsufficientFundsException("The balance cannot go below the minimum balance.");
    }
}

public class CurrentAccount : Account
{
    public decimal OverdraftLimit { get; set; } = 1000;
    public override string Type => "Current";

    protected override void CheckWithdrawRule(decimal amount)
    {
        if (Balance + OverdraftLimit < amount)
            throw new InsufficientFundsException("The overdraft limit has been exceeded.");
    }
}
