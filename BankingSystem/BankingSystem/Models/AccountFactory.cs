namespace BankingSystem.Models;

// Creator in the Factory Method pattern
public abstract class AccountCreator
{
    // The factory method: subclasses decide which account to create
    public abstract Account CreateAccount();
}

public class SavingsAccountCreator : AccountCreator
{
    public override Account CreateAccount() => new SavingsAccount();
}

public class CurrentAccountCreator : AccountCreator
{
    public override Account CreateAccount() => new CurrentAccount();
}

// Chooses the right creator from the account type text stored in the database or the form
public static class AccountCreators
{
    public static AccountCreator For(string type) => type switch
    {
        "Savings" => new SavingsAccountCreator(),
        "Current" => new CurrentAccountCreator(),
        _ => throw new ArgumentException("Unknown account type.")
    };

    public static Account Create(string type) => For(type).CreateAccount();
}
