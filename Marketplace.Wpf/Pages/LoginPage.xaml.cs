using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Services;

namespace Marketplace.Wpf.Pages;

public partial class LoginPage : Page
{
    public LoginPage()
    {
        InitializeComponent();
        Loaded += (_, _) => LoginBox.Focus();
    }

    private async void Submit_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(LoginBox.Text) || string.IsNullOrEmpty(PasswordInput.Password))
        {
            Ui.Error("Введите логин и пароль");
            return;
        }

        SubmitButton.IsEnabled = false;
        var ok = await Ui.RunAsync(async () =>
        {
            var auth = await ApiClient.LoginAsync(new LoginRequest
            {
                Login = LoginBox.Text.Trim(),
                Password = PasswordInput.Password
            });
            Session.SignIn(auth);
        });
        SubmitButton.IsEnabled = true;

        if (ok) Navigator.Go(new CatalogPage());
    }

    private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) Submit_Click(sender, e);
    }

    private void Register_Click(object sender, RoutedEventArgs e) => Navigator.Go(new RegisterPage());
}
