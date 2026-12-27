namespace BankingSystem.Models;

public class InsufficientFundsException : Exception
{
    public InsufficientFundsException(string message) : base(message) { }
}

public class AccountLockedException : Exception
{
    public AccountLockedException(string message) : base(message) { }
}

public class AccountFrozenException : Exception
{
    public AccountFrozenException(string message) : base(message) { }
}