using System.Windows;
using System.Windows.Controls;
using Marketplace.Wpf.Services;

namespace Marketplace.Wpf.Pages;

/// <summary>Состав заказа: товары, количество, цена на момент покупки, итог.</summary>
public partial class OrderDetailsPage : Page
{
    private readonly int _orderId;

    public OrderDetailsPage(int orderId)
    {
        InitializeComponent();
        _orderId = orderId;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await Ui.RunAsync(async () =>
        {
            var order = await ApiClient.GetOrderAsync(_orderId);
            TitleText.Text = $"Заказ №{order.OrderId} от {order.CreatedAt:dd.MM.yyyy HH:mm}";
            StatusText.Text = $"Статус: {order.StatusName}";
            DeliveryText.Text = $"{order.DeliveryName}. {order.Destination}";
            CustomerText.Text = Session.IsAdmin ? $"Покупатель: {order.UserLogin}" : "";
            ItemsGrid.ItemsSource = order.Items;
            TotalText.Text = $"Итого: {order.Total:N2} ₽";
        });
    }

    private void Back_Click(object sender, RoutedEventArgs e) => Navigator.Back();
}
