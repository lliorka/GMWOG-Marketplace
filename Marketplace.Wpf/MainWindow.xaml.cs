using System.Windows;
using Marketplace.Wpf.Pages;
using Marketplace.Wpf.Services;

namespace Marketplace.Wpf;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Navigator.Init(MainFrame);
        Session.Changed += UpdateMenu;
        UpdateMenu();
        Navigator.Go(new CatalogPage());
    }

    /// <summary>Гость видит только каталог; пользователь — корзину, избранное, заказы; админ — ещё и админку.</summary>
    private void UpdateMenu()
    {
        var auth = Session.IsAuthenticated;
        LoginButton.Visibility = auth ? Visibility.Collapsed : Visibility.Visible;
        RegisterButton.Visibility = auth ? Visibility.Collapsed : Visibility.Visible;
        LogoutButton.Visibility = auth ? Visibility.Visible : Visibility.Collapsed;
        FavoritesButton.Visibility = auth ? Visibility.Visible : Visibility.Collapsed;
        CartButton.Visibility = auth ? Visibility.Visible : Visibility.Collapsed;
        OrdersButton.Visibility = auth ? Visibility.Visible : Visibility.Collapsed;
        AdminButton.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        UserText.Text = auth ? $"{Session.Login}{(Session.IsAdmin ? " (админ)" : "")}" : "Гость";
    }

    private void Catalog_Click(object sender, RoutedEventArgs e) => Navigator.Go(new CatalogPage());
    private void Favorites_Click(object sender, RoutedEventArgs e) => Navigator.Go(new FavoritesPage());
    private void Cart_Click(object sender, RoutedEventArgs e) => Navigator.Go(new CartPage());
    private void Orders_Click(object sender, RoutedEventArgs e) => Navigator.Go(new OrdersPage());
    private void Admin_Click(object sender, RoutedEventArgs e) => Navigator.Go(new AdminPage());
    private void Login_Click(object sender, RoutedEventArgs e) => Navigator.Go(new LoginPage());
    private void Register_Click(object sender, RoutedEventArgs e) => Navigator.Go(new RegisterPage());

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        Session.SignOut();
        Navigator.Go(new CatalogPage());
    }
}
