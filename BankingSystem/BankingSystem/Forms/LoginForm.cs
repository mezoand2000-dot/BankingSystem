using BankingSystem.Models;
using BankingSystem.Services;

namespace BankingSystem.Forms;

public class LoginForm : Form
{
    private readonly TextBox txtUser = new();
    private readonly TextBox txtPass = new();
    private readonly Button btnLogin = new();
    private readonly Label lblMsg = new();
    private readonly AuthService _auth = new();

    public LoginForm()
    {
        Text = "Bank Login";
        ClientSize = new Size(360, 310);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        var title = new Label
        {
            Text = "Banking System",
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(95, 20)
        };

        var lblUser = new Label { Text = "Account Number / Username", AutoSize = true, Location = new Point(40, 70) };
        txtUser.Location = new Point(40, 92);
        txtUser.Width = 280;

        var lblPass = new Label { Text = "Password", AutoSize = true, Location = new Point(40, 130) };
        txtPass.Location = new Point(40, 152);
        txtPass.Width = 280;
        txtPass.UseSystemPasswordChar = true;

        btnLogin.Text = "Login";
        btnLogin.Location = new Point(40, 195);
        btnLogin.Size = new Size(280, 34);
        btnLogin.Click += BtnLogin_Click;

        lblMsg.AutoSize = false;
        lblMsg.Location = new Point(40, 238);
        lblMsg.Size = new Size(280, 60);
        lblMsg.ForeColor = Color.Firebrick;

        Controls.AddRange(new Control[] { title, lblUser, txtUser, lblPass, txtPass, btnLogin, lblMsg });
        AcceptButton = btnLogin;
    }

    private void BtnLogin_Click(object? sender, EventArgs e)
    {
        lblMsg.Text = "";
        try
        {
            User user = _auth.Login(txtUser.Text, txtPass.Text);
            Session.CurrentUser = user;
            txtPass.Clear();

            Hide();
            if (user.Role == "Admin")
            {
                using var admin = new AdminForm();
                admin.ShowDialog();
            }
            else
            {
                using var customer = new CustomerForm(user);
                customer.ShowDialog();
            }
            Session.CurrentUser = null;
            Show();
        }
        catch (AccountLockedException ex)
        {
            lblMsg.Text = ex.Message;
        }
        catch (UnauthorizedAccessException ex)
        {
            lblMsg.Text = ex.Message;
        }
        catch (ArgumentException ex)
        {
            lblMsg.Text = ex.Message;
        }
        catch (Exception ex)
        {
            lblMsg.Text = "An unexpected error occurred: " + ex.Message;
            Show();
        }
    }
}