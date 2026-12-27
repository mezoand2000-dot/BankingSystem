using BankingSystem.Services;

namespace BankingSystem.Forms;

public class ChangePasswordForm : Form
{
    private readonly int _userId;
    private readonly AuthService _auth = new();
    private readonly TextBox txtOld = new();
    private readonly TextBox txtNew = new();
    private readonly TextBox txtConfirm = new();

    public ChangePasswordForm(int userId)
    {
        _userId = userId;

        Text = "Change password";
        ClientSize = new Size(340, 260);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        AddRow("Old password", txtOld, 15);
        AddRow("New password", txtNew, 75);
        AddRow("Confirm new password", txtConfirm, 135);

        var btnSave = new Button { Text = "Save", Location = new Point(20, 205), Size = new Size(300, 34) };
        btnSave.Click += BtnSave_Click;
        Controls.Add(btnSave);
        AcceptButton = btnSave;
    }

    private void AddRow(string label, TextBox box, int top)
    {
        Controls.Add(new Label { Text = label, AutoSize = true, Location = new Point(20, top) });
        box.Location = new Point(20, top + 22);
        box.Width = 300;
        box.UseSystemPasswordChar = true;
        Controls.Add(box);
    }

    private void BtnSave_Click(object? sender, EventArgs e)
    {
        try
        {
            if (txtNew.Text != txtConfirm.Text)
                throw new ArgumentException("The new password and its confirmation are not the same.");

            _auth.ChangePassword(_userId, txtOld.Text, txtNew.Text);
            MessageBox.Show("Password changed successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }
        catch (Exception ex) when (ex is ArgumentException or UnauthorizedAccessException)
        {
            MessageBox.Show(ex.Message, "Password not changed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show("An unexpected error occurred: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
