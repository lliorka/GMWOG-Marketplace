using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Services;
using Marketplace.Wpf.Windows;

namespace Marketplace.Wpf.Views;

/// <summary>Товары: добавление, редактирование, остатки, доступность. Удаления нет — история заказов должна быть целостной.</summary>
public partial class AdminProductsView : UserControl
{
    public AdminProductsView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await Ui.RunAsync(async () =>
            ProductsGrid.ItemsSource = await ApiClient.GetProductsAsync(new ProductQuery { Search = SearchBox.Text }));
    }

    private ProductDto? Selected()
    {
        if (ProductsGrid.SelectedItem is ProductDto p) return p;
        Ui.Error("Выберите товар в таблице");
        return null;
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private async void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) await LoadAsync();
    }

    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        var window = new ProductEditWindow(null) { Owner = Window.GetWindow(this) };
        if (window.ShowDialog() == true) await LoadAsync();
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        var product = Selected();
        if (product == null) return;
        var window = new ProductEditWindow(product) { Owner = Window.GetWindow(this) };
        if (window.ShowDialog() == true) await LoadAsync();
    }

    private void ProductsGrid_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ProductsGrid.SelectedItem != null) Edit_Click(sender, e);
    }

    private async void Stock_Click(object sender, RoutedEventArgs e)
    {
        var product = Selected();
        if (product == null) return;

        var input = InputDialog.Ask(Window.GetWindow(this), "Остаток на складе",
            $"Новое количество «{product.Name}» на складе:", product.StockQuantity.ToString());
        if (input == null) return;

        if (!int.TryParse(input, out var stock) || stock < 0)
        {
            Ui.Error("Остаток должен быть целым числом не меньше нуля");
            return;
        }

        if (await Ui.RunAsync(() => ApiClient.SetStockAsync(product.ProductId, stock)))
            await LoadAsync();
    }

    private async void ToggleAvailability_Click(object sender, RoutedEventArgs e)
    {
        var product = Selected();
        if (product == null) return;
        var newValue = !product.IsAvailable;
        var text = newValue ? "сделать доступным для покупки" : "сделать недоступным для покупки";
        if (!Ui.Confirm($"«{product.Name}»: {text}?")) return;

        if (await Ui.RunAsync(() => ApiClient.SetAvailabilityAsync(product.ProductId, newValue)))
            await LoadAsync();
    }
}
