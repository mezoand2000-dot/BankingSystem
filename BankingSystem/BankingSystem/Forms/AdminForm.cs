using BankingSystem.Data;
using BankingSystem.Models;

namespace BankingSystem.Forms;

public class AdminForm : Form
{
    private readonly IAccountRepository _repo = new AccountRepository();
    private readonly DataGridView grid = new();
    private readonly TextBox txtSearch = new();
    private readonly ComboBox cmbType = new();
    private readonly TextBox txtPassword = new();
    private readonly NumericUpDown numDeposit = new();

    public AdminForm()
    {
        Text = "Admin Panel";
        ClientSize = new Size(920, 620);
        MinimumSize = new Size(920, 620);
        StartPosition = FormStartPosition.CenterScreen;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 175));

        layout.Controls.Add(BuildTopBar(), 0, 0);
        layout.Controls.Add(grid, 0, 1);
        layout.Controls.Add(BuildBottomPanel(), 0, 2);
        Controls.Add(layout);

        SetupGrid();
        LoadData();
    }

    private Control BuildTopBar()
    {
        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(8) };

        txtSearch.Width = 260;
        txtSearch.PlaceholderText = "Search by account number";

        var btnSearch = new Button { Text = "Search", AutoSize = true };
        btnSearch.Click += (s, e) => LoadData(txtSearch.Text);

        var btnAll = new Button { Text = "Show All", AutoSize = true };
        btnAll.Click += (s, e) => { txtSearch.Clear(); LoadData(); };

        var btnReports = new Button { Text = "Reports", AutoSize = true };
        btnReports.Click += (s, e) => { using var f = new ReportsForm(); f.ShowDialog(); };

        bar.Controls.AddRange(new Control[] { txtSearch, btnSearch, btnAll, btnReports });
        return bar;
    }

    private Control BuildBottomPanel()
    {
        var panel = new Panel { Dock = DockStyle.Fill };

        var gbCreate = new GroupBox { Text = "Create New Account", Location = new Point(10, 5), Size = new Size(520, 160) };

        gbCreate.Controls.Add(new Label { Text = "Type", AutoSize = true, Location = new Point(15, 33) });
        cmbType.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbType.Items.AddRange(new object[] { "Savings", "Current" });
        cmbType.SelectedIndex = 0;
        cmbType.Location = new Point(120, 30);
        cmbType.Width = 150;
        gbCreate.Controls.Add(cmbType);

        gbCreate.Controls.Add(new Label { Text = "Password", AutoSize = true, Location = new Point(15, 68) });
        txtPassword.Location = new Point(120, 65);
        txtPassword.Width = 150;
        gbCreate.Controls.Add(txtPassword);

        gbCreate.Controls.Add(new Label { Text = "Initial deposit", AutoSize = true, Location = new Point(15, 103) });
        numDeposit.Location = new Point(120, 100);
        numDeposit.Width = 150;
        numDeposit.DecimalPlaces = 2;
        numDeposit.Maximum = 1_000_000_000;
        gbCreate.Controls.Add(numDeposit);

        var btnCreate = new Button { Text = "Create Account", Location = new Point(300, 62), Size = new Size(200, 40) };
        btnCreate.Click += BtnCreate_Click;
        gbCreate.Controls.Add(btnCreate);

        var gbActions = new GroupBox { Text = "Selected Account", Location = new Point(545, 5), Size = new Size(350, 160) };

        var btnFreeze = new Button { Text = "Freeze Account", Location = new Point(15, 25), Size = new Size(320, 32) };
        btnFreeze.Click += (s, e) => ChangeStatus(false);

        var btnActivate = new Button { Text = "Activate Account", Location = new Point(15, 65), Size = new Size(320, 32) };
        btnActivate.Click += (s, e) => ChangeStatus(true);

        var btnUnlock = new Button { Text = "Unlock Login", Location = new Point(15, 105), Size = new Size(320, 32) };
        btnUnlock.Click += BtnUnlock_Click;

        gbActions.Controls.AddRange(new Control[] { btnFreeze, btnActivate, btnUnlock });

        panel.Controls.Add(gbCreate);
        panel.Controls.Add(gbActions);
        return panel;
    }

    private void SetupGrid()
    {
        grid.Dock = DockStyle.Fill;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.MultiSelect = false;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
    }

    private void LoadData(string? search = null)
    {
        try
        {
            grid.DataSource = _repo.GetAll(search);

            if (grid.Columns[nameof(AccountSummary.Id)] is { } c1) c1.Visible = false;
            if (grid.Columns[nameof(AccountSummary.UserId)] is { } c2) c2.Visible = false;
            if (grid.Columns[nameof(AccountSummary.Balance)] is { } c3) c3.DefaultCellStyle.Format = "N2";
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not load data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private AccountSummary? GetSelected()
    {
        var selected = grid.CurrentRow?.DataBoundItem as AccountSummary;
        if (selected == null)
            MessageBox.Show("Please select an account from the table first.", "No selection", MessageBoxButtons.OK, MessageBoxIcon.Information);
        return selected;
    }

    private void BtnCreate_Click(object? sender, EventArgs e)
    {
        try
        {
            Account acc = _repo.CreateAccount(cmbType.SelectedItem!.ToString()!, txtPassword.Text, numDeposit.Value);

            MessageBox.Show(
                $"Account created successfully.\n\nAccount Number: {acc.AccountNumber}\nTemporary password: {txtPassword.Text}\n\nGive these details to the customer. The customer should change the password after the first login.",
                "Account created", MessageBoxButtons.OK, MessageBoxIcon.Information);

            txtPassword.Clear();
            numDeposit.Value = 0;
            LoadData();
        }
        catch (ArgumentException ex)
        {
            MessageBox.Show(ex.Message, "Invalid input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show("An error occurred: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ChangeStatus(bool active)
    {
        var selected = GetSelected();
        if (selected == null) return;

        string action = active ? "activate" : "freeze";
        if (MessageBox.Show($"Do you really want to {action} account {selected.AccountNumber}?", "Please confirm",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        _repo.SetActive(selected.Id, active);
        LoadData(txtSearch.Text);
    }

    private void BtnUnlock_Click(object? sender, EventArgs e)
    {
        var selected = GetSelected();
        if (selected == null) return;

        if (MessageBox.Show($"Unlock the login of account {selected.AccountNumber}?", "Please confirm",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        _repo.UnlockUser(selected.UserId);
        LoadData(txtSearch.Text);
    }
}