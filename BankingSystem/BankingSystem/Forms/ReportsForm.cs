using BankingSystem.Models;
using BankingSystem.Services;

namespace BankingSystem.Forms;

public class ReportsForm : Form
{
    private readonly ReportService _service = new();
    private readonly Label lblSummary = new();
    private readonly DataGridView grid = new();

    public ReportsForm()
    {
        Text = "Reports";
        ClientSize = new Size(820, 540);
        MinimumSize = new Size(820, 540);
        StartPosition = FormStartPosition.CenterParent;

        var gb = new GroupBox
        {
            Text = "Bank Summary",
            Location = new Point(10, 10),
            Size = new Size(800, 150),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };

        lblSummary.AutoSize = true;
        lblSummary.Font = new Font("Segoe UI", 11);
        lblSummary.Location = new Point(15, 28);
        gb.Controls.Add(lblSummary);

        var btnRefresh = new Button { Text = "Refresh", Location = new Point(690, 25), Size = new Size(95, 32) };
        btnRefresh.Click += (s, e) => LoadReport();
        gb.Controls.Add(btnRefresh);

        var lblRecent = new Label
        {
            Text = "Latest transactions",
            AutoSize = true,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Location = new Point(12, 172)
        };

        grid.Location = new Point(10, 198);
        grid.Size = new Size(800, 332);
        grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

        Controls.AddRange(new Control[] { gb, lblRecent, grid });

        LoadReport();
    }

    private void LoadReport()
    {
        try
        {
            ReportSummary s = _service.GetSummary();
            lblSummary.Text =
                $"Total accounts: {s.TotalAccounts}   |   Active: {s.ActiveAccounts}   |   Frozen: {s.FrozenAccounts}\n\n" +
                $"Total balance of all accounts: {s.TotalBalance:N2}\n\n" +
                $"Transactions today: {s.TransactionsToday}";

            grid.DataSource = _service.GetRecentTransactions();
            if (grid.Columns[nameof(RecentTransaction.Amount)] is { } col)
                col.DefaultCellStyle.Format = "N2";
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not load the report: " + ex.Message, "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}