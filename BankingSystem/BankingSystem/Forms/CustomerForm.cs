using BankingSystem.Models;
using BankingSystem.Services;

namespace BankingSystem.Forms;

public class CustomerForm : Form
{
    private readonly User _user;
    private readonly TransactionService _service = new();
    private Account _account = null!;

    private readonly Label lblAccount = new();
    private readonly Label lblBalance = new();
    private readonly Label lblInfo = new();
    private readonly NumericUpDown numAmount = new();
    private readonly TextBox txtTarget = new();
    private readonly DataGridView grid = new();

    public CustomerForm(User user)
    {
        _user = user;

        Text = "My Account";
        ClientSize = new Size(760, 620);
        MinimumSize = new Size(760, 620);
        StartPosition = FormStartPosition.CenterScreen;

        BuildAccountBox();
        BuildOperationsBox();
        BuildHistoryGrid();

        RefreshData();
    }

    private void BuildAccountBox()
    {
        var gb = new GroupBox
        {
            Text = "Account",
            Location = new Point(10, 10),
            Size = new Size(740, 105),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };

        lblAccount.AutoSize = true;
        lblAccount.Location = new Point(15, 25);

        lblBalance.AutoSize = true;
        lblBalance.Font = new Font("Segoe UI", 16, FontStyle.Bold);
        lblBalance.Location = new Point(15, 48);

        lblInfo.AutoSize = true;
        lblInfo.Location = new Point(15, 82);

        gb.Controls.AddRange(new Control[] { lblAccount, lblBalance, lblInfo });
        Controls.Add(gb);
    }

    private void BuildOperationsBox()
    {
        var gb = new GroupBox
        {
            Text = "Operations",
            Location = new Point(10, 125),
            Size = new Size(740, 135),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };

        gb.Controls.Add(new Label { Text = "Amount", AutoSize = true, Location = new Point(15, 36) });
        numAmount.Location = new Point(120, 32);
        numAmount.Width = 150;
        numAmount.DecimalPlaces = 2;
        numAmount.Maximum = 1_000_000_000;
        gb.Controls.Add(numAmount);

        var btnDeposit = new Button { Text = "Deposit", Location = new Point(300, 28), Size = new Size(140, 32) };
        btnDeposit.Click += (s, e) => Run(
            () => _service.Deposit(_account.Id, numAmount.Value), "Deposit completed successfully.");
        gb.Controls.Add(btnDeposit);

        var btnWithdraw = new Button { Text = "Withdraw", Location = new Point(450, 28), Size = new Size(140, 32) };
        btnWithdraw.Click += (s, e) => Run(
            () => _service.Withdraw(_account.Id, numAmount.Value), "Withdrawal completed successfully.");
        gb.Controls.Add(btnWithdraw);

        gb.Controls.Add(new Label { Text = "Transfer to (account no.)", AutoSize = true, Location = new Point(15, 87) });
        txtTarget.Location = new Point(190, 83);
        txtTarget.Width = 200;
        gb.Controls.Add(txtTarget);

        var btnTransfer = new Button { Text = "Transfer", Location = new Point(410, 79), Size = new Size(180, 32) };
        btnTransfer.Click += (s, e) => Run(
            () => _service.Transfer(_account.Id, txtTarget.Text, numAmount.Value), "Transfer completed successfully.");
        gb.Controls.Add(btnTransfer);

        var btnPassword = new Button { Text = "Change password", Location = new Point(600, 79), Size = new Size(170, 32) };
        btnPassword.Click += (s, e) => { using var f = new ChangePasswordForm(_user.Id); f.ShowDialog(); };
        gb.Controls.Add(btnPassword);

        Controls.Add(gb);
    }

    private void BuildHistoryGrid()
    {
        grid.Location = new Point(10, 270);
        grid.Size = new Size(740, 340);
        grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        Controls.Add(grid);
    }

    private void RefreshData()
    {
        _account = _service.GetAccountByUserId(_user.Id);

        lblAccount.Text =
            $"Account: {_account.AccountNumber}   |   Type: {_account.Type}   |   Status: {(_account.IsActive ? "Active" : "Frozen")}";
        lblBalance.Text = $"Balance: {_account.Balance:N2}";

        string rule = _account is CurrentAccount cur
            ? $"Overdraft limit: {cur.OverdraftLimit:N0}"
            : $"Minimum balance: {SavingsAccount.MinBalance:N0}";
        lblInfo.Text = $"{rule}   |   Daily withdraw limit: {TransactionService.DailyWithdrawLimit:N0}";

        grid.DataSource = _service.GetHistory(_account.Id);
        if (grid.Columns[nameof(TransactionView.Amount)] is { } col)
            col.DefaultCellStyle.Format = "N2";
    }

    private void Run(Action operation, string successMessage)
    {
        try
        {
            operation();
            MessageBox.Show(successMessage, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            numAmount.Value = 0;
            txtTarget.Clear();
            RefreshData();
        }
        catch (Exception ex) when (
            ex is ArgumentException or InsufficientFundsException or
            AccountFrozenException or InvalidOperationException)
        {
            MessageBox.Show(ex.Message, "Operation failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show("An unexpected error occurred: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}