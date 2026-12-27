# Banking System

A bank account management desktop application written in C# (.NET 10, WinForms) with SQLite.
Built for the Unit 22 Application Development assignment (HND Computing).

## Features

- Employee (admin) panel: create Savings and Current accounts, freeze or activate accounts, unlock locked logins, view reports.
- Customer screen: deposit, withdraw, transfer to another account, view balance and transaction history, change password.
- Passwords are hashed with BCrypt. A login locks after 3 wrong attempts.

## Business rules

- Savings account: balance cannot go below 100.
- Current account: overdraft up to 1000.
- Daily limit: 5000 for withdrawals plus outgoing transfers.
- Transfers run inside one SQL transaction (all or nothing).

## Design patterns

Factory Method (account creation), Template Method (withdraw rules), Singleton (session), Facade (transaction service), Repository (account data).

## How to run

1. Install Visual Studio with the .NET desktop development workload (.NET 10, Windows).
2. Open `BankingSystem/BankingSystem.slnx`.
3. Right-click the `BankingSystem` project and choose Set as Startup Project, then press F5.
4. The database file `bank.db` is created automatically on first run.

Test login (for testing only): `admin` / `Admin@123`

## How to run the tests

In Visual Studio choose Test > Run All Tests. There are 47 automated xUnit tests, and all pass.

## Known limitations

Money is stored as REAL, there is no audit log, the default admin password is fixed, role checks are in the forms, there is no concurrency control, and a locked admin account can only be recovered by deleting `bank.db`. These are discussed in the report.

## Author

Mazen Mohamed Lashein
