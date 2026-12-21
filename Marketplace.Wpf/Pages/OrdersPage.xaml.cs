using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Services;

namespace Marketplace.Wpf.Pages;

public partial class OrdersPage : Page
{
    private bool _initialized;

    public OrdersPage()
    {
        InitializeComponent();
        _initialized = true;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var newestFirst = SortBox.SelectedIndex != 1;
        await Ui.RunAsync(async () =>
        {
            var orders = await ApiClient.GetMyOrdersAsync(newestFirst);
            OrdersGrid.ItemsSource = orders;
            EmptyText.Visibility = orders.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        });
    }

    private async void Sort_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_initialized) await LoadAsync();
    }

    private void Open_Click(object sender, RoutedEventArgs e) => OpenSelected();

    private void OrdersGrid_DoubleClick(object sender, MouseButtonEventArgs e) => OpenSelected();

    private void OpenSelected()
    {
        if (OrdersGrid.SelectedItem is OrderDto order)
            Navigator.Go(new OrderDetailsPage(order.OrderId));
        else
            Ui.Error("Выберите заказ в списке");
    }
}
