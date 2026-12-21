using System.Windows;
using System.Windows.Controls;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Services;

namespace Marketplace.Wpf.Pages;

/// <summary>
/// Оформление заказа. Работает в двух режимах:
/// всей корзины (конструктор без параметров) и «купить сейчас» (один товар).
/// </summary>
public partial class CheckoutPage : Page
{
    private readonly ProductDto? _buyNowProduct;
    private readonly int _buyNowQuantity;
    private decimal _total;

    /// <summary>Оформление всей корзины.</summary>
    public CheckoutPage()
    {
        InitializeComponent();
        ModeText.Text = "Товары из корзины";
        Loaded += async (_, _) => await LoadAsync();
    }

    /// <summary>Покупка одного товара сразу.</summary>
    public CheckoutPage(ProductDto product, int quantity) : this()
    {
        _buyNowProduct = product;
        _buyNowQuantity = quantity;
        ModeText.Text = "Покупка одного товара";
    }

    private async Task LoadAsync()
    {
        await Ui.RunAsync(async () =>
        {
            List<CartItemDto> items;
            if (_buyNowProduct != null)
            {
                items = new List<CartItemDto>
                {
                    new()
                    {
                        ProductId = _buyNowProduct.ProductId,
                        Name = _buyNowProduct.Name,
                        Price = _buyNowProduct.Price,
                        Quantity = _buyNowQuantity,
                        StockQuantity = _buyNowProduct.StockQuantity,
                        IsAvailable = _buyNowProduct.IsAvailable
                    }
                };
            }
            else
            {
                items = (await ApiClient.GetCartAsync()).Items;
            }

            ItemsGrid.ItemsSource = items;
            _total = items.Sum(i => i.Total);
            TotalText.Text = $"Итого: {_total:N2} ₽";

            PickupBox.ItemsSource = await ApiClient.GetPickupPointsAsync();
            if (PickupBox.Items.Count > 0) PickupBox.SelectedIndex = 0;

            // Правило: доставка по адресу — только для заказов дороже 600 ₽.
            var courierAllowed = MarketplaceRules.IsCourierAllowed(_total);
            CourierRadio.IsEnabled = courierAllowed;
            CourierHint.Text = courierAllowed
                ? ""
                : $"Доставка по адресу доступна для заказов дороже {MarketplaceRules.CourierMinTotal:N0} ₽. " +
                  "Сейчас доступен только самовывоз.";
            if (!courierAllowed) PickupRadio.IsChecked = true;

            SubmitButton.IsEnabled = items.Count > 0;
            UpdateDeliveryFields();
        });
    }

    private void Delivery_Changed(object sender, RoutedEventArgs e) => UpdateDeliveryFields();

    private void UpdateDeliveryFields()
    {
        // Событие Checked может прийти до InitializeComponent всех элементов.
        if (PickupBox == null || AddressBox == null) return;
        var courier = CourierRadio.IsChecked == true;
        AddressBox.IsEnabled = courier;
        PickupBox.IsEnabled = !courier;
    }

    private async void Submit_Click(object sender, RoutedEventArgs e)
    {
        var courier = CourierRadio.IsChecked == true;
        var request = _buyNowProduct != null
            ? new BuyNowRequest { ProductId = _buyNowProduct.ProductId, Quantity = _buyNowQuantity }
            : new CheckoutRequest();

        if (courier)
        {
            if (string.IsNullOrWhiteSpace(AddressBox.Text))
            {
                Ui.Error("Укажите адрес доставки");
                return;
            }
            request.DeliveryType = DeliveryType.Courier;
            request.DeliveryAddress = AddressBox.Text.Trim();
        }
        else
        {
            if (PickupBox.SelectedItem is not PickupPointDto point)
            {
                Ui.Error("Выберите пункт выдачи");
                return;
            }
            request.DeliveryType = DeliveryType.Pickup;
            request.PickupPointId = point.PickupPointId;
        }

        SubmitButton.IsEnabled = false;
        OrderDto? order = null;
        await Ui.RunAsync(async () =>
        {
            order = request is BuyNowRequest buyNow
                ? await ApiClient.BuyNowAsync(buyNow)
                : await ApiClient.CheckoutAsync(request);
        });
        SubmitButton.IsEnabled = true;

        if (order != null)
        {
            Ui.Info($"Заказ №{order.OrderId} оформлен на сумму {order.Total:N2} ₽");
            Navigator.Go(new OrderDetailsPage(order.OrderId));
        }
    }

    private void Back_Click(object sender, RoutedEventArgs e) => Navigator.Back();
}
