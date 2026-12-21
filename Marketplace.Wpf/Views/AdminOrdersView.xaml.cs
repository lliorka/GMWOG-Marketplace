using System.Windows;
using System.Windows.Controls;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Models;
using Marketplace.Wpf.Pages;
using Marketplace.Wpf.Services;

namespace Marketplace.Wpf.Views;

/// <summary>Все заказы пользователей и смена их статуса.</summary>
public partial class AdminOrdersView : UserControl
{
    private bool _initialized;

    public AdminOrdersView()
    {
        InitializeComponent();

        var statuses = MarketplaceRules.StatusNames
            .Select(s => new Option<OrderStatusType?>(s.Key, s.Value))
            .ToList();

        var filter = new List<Option<OrderStatusType?>> { new(null, "Все статусы") };
        filter.AddRange(statuses);
        FilterBox.ItemsSource = filter;
        FilterBox.SelectedIndex = 0;

        NewStatusBox.ItemsSource = statuses;
        NewStatusBox.SelectedIndex = 1;

        _initialized = true;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var status = (FilterBox.SelectedItem as Option<OrderStatusType?>)?.Value;
        var newestFirst = SortBox.SelectedIndex != 1;
        await Ui.RunAsync(async () => OrdersGrid.ItemsSource = await ApiClient.GetAllOrdersAsync(status, newestFirst));
    }

    private async void Filter_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_initialized) await LoadAsync();
    }

    private async void ApplyStatus_Click(object sender, RoutedEventArgs e)
    {
        if (OrdersGrid.SelectedItem is not OrderDto order)
        {
            Ui.Error("Выберите заказ в таблице");
            return;
        }
        if (NewStatusBox.SelectedItem is not Option<OrderStatusType?> { Value: { } status })
        {
            Ui.Error("Выберите новый статус");
            return;
        }

        if (status == OrderStatusType.Cancelled &&
            !Ui.Confirm($"Отменить заказ №{order.OrderId}? Товары вернутся на склад."))
            return;

        if (await Ui.RunAsync(() => ApiClient.UpdateOrderStatusAsync(order.OrderId, status)))
            await LoadAsync();
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        if (OrdersGrid.SelectedItem is OrderDto order)
            Navigator.Go(new OrderDetailsPage(order.OrderId));
        else
            Ui.Error("Выберите заказ в таблице");
    }
}
