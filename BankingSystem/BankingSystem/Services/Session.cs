using BankingSystem.Models;

namespace BankingSystem.Services;

// Singleton: the application has only one session, shared by all forms
public sealed class Session
{
    private static readonly Lazy<Session> _instance = new(() => new Session());

    private Session() { }

    public static Session Instance => _instance.Value;

    public User? User { get; set; }

    // Shortcut used by the forms
    public static User? CurrentUser
    {
        get => Instance.User;
        set => Instance.User = value;
    }
}
