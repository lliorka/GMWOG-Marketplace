using System.Windows;
using System.Windows.Controls;
using Marketplace.Wpf.Services;

namespace Marketplace.Wpf.Pages;

public partial class FavoritesPage : Page
{
    public FavoritesPage()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await Ui.RunAsync(async () =>
        {
            var items = await ApiClient.GetFavoritesAsync();
            ItemsList.ItemsSource = items;
            EmptyText.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        });
    }

    private static int IdOf(object sender) => (int)((Button)sender).Tag;

    private void Open_Click(object sender, RoutedEventArgs e) => Navigator.Go(new ProductPage(IdOf(sender)));

    private async void ToCart_Click(object sender, RoutedEventArgs e)
    {
        if (await Ui.RunAsync(() => ApiClient.MoveFavoriteToCartAsync(IdOf(sender))))
        {
            Ui.Info("Товар перенесён в корзину");
            await LoadAsync();
        }
    }

    private async void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (await Ui.RunAsync(() => ApiClient.RemoveFromFavoritesAsync(IdOf(sender))))
            await LoadAsync();
    }
}
