using System.Windows;
using System.Windows.Controls;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Services;

namespace Marketplace.Wpf.Pages;

public partial class RegisterPage : Page
{
    public RegisterPage()
    {
        InitializeComponent();
    }

    private async void Submit_Click(object sender, RoutedEventArgs e)
    {
        var login = LoginBox.Text.Trim();
        if (login.Length < 3)
        {
            Ui.Error("Логин должен быть не короче 3 символов");
            return;
        }
        if (PasswordInput.Password.Length < 6)
        {
            Ui.Error("Пароль должен быть не короче 6 символов");
            return;
        }
        // Проверяем и на клиенте, и на сервере: сервер — главный источник правды.
        if (PasswordInput.Password != ConfirmBox.Password)
        {
            Ui.Error("Пароли не совпадают");
            return;
        }

        SubmitButton.IsEnabled = false;
        var ok = await Ui.RunAsync(async () =>
        {
            var auth = await ApiClient.RegisterAsync(new RegisterRequest
            {
                Login = login,
                Password = PasswordInput.Password,
                ConfirmPassword = ConfirmBox.Password
            });
            Session.SignIn(auth);
        });
        SubmitButton.IsEnabled = true;

        if (ok)
        {
            Ui.Info($"Добро пожаловать, {Session.Login}!");
            Navigator.Go(new CatalogPage());
        }
    }

    private void Login_Click(object sender, RoutedEventArgs e) => Navigator.Go(new LoginPage());
}
