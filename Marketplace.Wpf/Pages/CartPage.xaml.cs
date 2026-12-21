using System.Windows;
using System.Windows.Controls;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Services;

namespace Marketplace.Wpf.Pages;

public partial class CartPage : Page
{
    private CartDto _cart = new();

    public CartPage()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await Ui.RunAsync(async () =>
        {
            _cart = await ApiClient.GetCartAsync();
            ItemsList.ItemsSource = _cart.Items;

            var empty = _cart.Items.Count == 0;
            EmptyText.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            CheckoutButton.IsEnabled = !empty;
            TotalText.Text = $"Итого: {_cart.Total:N2} ₽";
            DeliveryHint.Text = empty
                ? ""
                : MarketplaceRules.IsCourierAllowed(_cart.Total)
                    ? "Доступны доставка по адресу и самовывоз"
                    : $"Доставка по адресу — от {MarketplaceRules.CourierMinTotal:N0} ₽, сейчас доступен только самовывоз";
        });
    }

    private CartItemDto? FindItem(object sender)
    {
        var id = (int)((Button)sender).Tag;
        return _cart.Items.FirstOrDefault(i => i.ProductId == id);
    }

    private async void Increase_Click(object sender, RoutedEventArgs e)
    {
        var item = FindItem(sender);
        if (item == null) return;
        if (await Ui.RunAsync(() => ApiClient.UpdateCartQuantityAsync(item.ProductId, item.Quantity + 1)))
            await LoadAsync();
    }

    private async void Decrease_Click(object sender, RoutedEventArgs e)
    {
        var item = FindItem(sender);
        if (item == null) return;

        if (item.Quantity <= 1)
        {
            Remove_Click(sender, e);
            return;
        }

        if (await Ui.RunAsync(() => ApiClient.UpdateCartQuantityAsync(item.ProductId, item.Quantity - 1)))
            await LoadAsync();
    }

    private async void Remove_Click(object sender, RoutedEventArgs e)
    {
        var item = FindItem(sender);
        if (item == null || !Ui.Confirm($"Удалить «{item.Name}» из корзины?")) return;
        if (await Ui.RunAsync(() => ApiClient.RemoveFromCartAsync(item.ProductId)))
            await LoadAsync();
    }

    private void Checkout_Click(object sender, RoutedEventArgs e)
    {
        var unavailable = _cart.Items.Where(i => !i.CanBuy).Select(i => i.Name).ToList();
        if (unavailable.Count > 0)
        {
            Ui.Error("Эти товары сейчас нельзя купить в таком количестве:\n" + string.Join("\n", unavailable) +
                     "\n\nИзмените количество или удалите их из корзины.");
            return;
        }
        Navigator.Go(new CheckoutPage());
    }
}
