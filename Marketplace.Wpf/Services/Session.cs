using Marketplace.Shared;
using Marketplace.Shared.Dtos;

namespace Marketplace.Wpf.Services;

/// <summary>Текущий пользователь приложения. Без входа — гость.</summary>
public static class Session
{
    public static string? Token { get; private set; }
    public static int UserId { get; private set; }
    public static string Login { get; private set; } = "";
    public static string Role { get; private set; } = "";

    public static bool IsAuthenticated => Token != null;
    public static bool IsAdmin => Role == RoleNames.Admin;

    /// <summary>Срабатывает при входе и выходе — MainWindow обновляет меню.</summary>
    public static event Action? Changed;

    public static void SignIn(AuthResponse auth)
    {
        Token = auth.Token;
        UserId = auth.UserId;
        Login = auth.Login;
        Role = auth.Role;
        Changed?.Invoke();
    }

    public static void SignOut()
    {
        Token = null;
        UserId = 0;
        Login = "";
        Role = "";
        Changed?.Invoke();
    }
}
