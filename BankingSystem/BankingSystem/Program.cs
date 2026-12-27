using BankingSystem.Data;
using BankingSystem.Forms;

namespace BankingSystem;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        DatabaseHelper.Initialize();
        Application.Run(new LoginForm());
    }
}