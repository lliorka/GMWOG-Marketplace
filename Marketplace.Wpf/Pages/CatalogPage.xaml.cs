using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Models;
using Marketplace.Wpf.Services;

namespace Marketplace.Wpf.Pages;

/// <summary>Каталог доступен всем, включая гостей.</summary>
public partial class CatalogPage : Page
{
    private bool _loaded;

    public CatalogPage()
    {
        InitializeComponent();

        SortBox.ItemsSource = new List<Option<string>>
        {
            new("name", "По названию"),
            new("price_asc", "Сначала дешёвые"),
            new("price_desc", "Сначала дорогие"),
            new("rating", "По рейтингу")
        };
        SortBox.SelectedIndex = 0;

        Loaded += async (_, _) =>
        {
            // Страница может загружаться повторно при навигации «назад» — категории грузим один раз.
            if (!_loaded)
            {
                _loaded = true;
                await LoadCategoriesAsync();
            }
            await LoadProductsAsync();
        };
    }

    private async Task LoadCategoriesAsync()
    {
        await Ui.RunAsync(async () =>
        {
            var categories = await ApiClient.GetCategoriesAsync();
            categories.Insert(0, new CategoryDto { CategoryId = 0, Name = "Все категории" });
            CategoryBox.ItemsSource = categories;
            CategoryBox.SelectedIndex = 0;
        });
    }

    private async Task LoadProductsAsync()
    {
        decimal? minPrice = null, maxPrice = null;
        if (!string.IsNullOrWhiteSpace(MinPriceBox.Text))
        {
            if (!Ui.TryParseDecimal(MinPriceBox.Text, out var v)) { Ui.Error("Некорректная минимальная цена"); return; }
            minPrice = v;
        }
        if (!string.IsNullOrWhiteSpace(MaxPriceBox.Text))
        {
            if (!Ui.TryParseDecimal(MaxPriceBox.Text, out var v)) { Ui.Error("Некорректная максимальная цена"); return; }
            maxPrice = v;
        }
        if (minPrice > maxPrice)
        {
            Ui.Error("Минимальная цена больше максимальной");
            return;
        }

        var query = new ProductQuery
        {
            Search = SearchBox.Text,
            CategoryId = (CategoryBox.SelectedItem as CategoryDto)?.CategoryId,
            MinPrice = minPrice,
            MaxPrice = maxPrice,
            OnlyAvailable = OnlyAvailableBox.IsChecked == true,
            Sort = (SortBox.SelectedItem as Option<string>)?.Value
        };

        await Ui.RunAsync(async () =>
        {
            var products = await ApiClient.GetProductsAsync(query);
            ProductsList.ItemsSource = products;
            CountText.Text = products.Count == 0 ? "Ничего не найдено" : $"Найдено товаров: {products.Count}";
        });
    }

    private async void Search_Click(object sender, RoutedEventArgs e) => await LoadProductsAsync();

    private async void Filter_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) await LoadProductsAsync();
    }

    private async void Reset_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = "";
        MinPriceBox.Text = "";
        MaxPriceBox.Text = "";
        OnlyAvailableBox.IsChecked = false;
        CategoryBox.SelectedIndex = 0;
        SortBox.SelectedIndex = 0;
        await LoadProductsAsync();
    }

    private void Details_Click(object sender, RoutedEventArgs e) =>
        Navigator.Go(new ProductPage((int)((Button)sender).Tag));

    private async void AddToCart_Click(object sender, RoutedEventArgs e)
    {
        if (!Ui.RequireLogin()) return;
        var id = (int)((Button)sender).Tag;
        if (await Ui.RunAsync(() => ApiClient.AddToCartAsync(id)))
            Ui.Info("Товар добавлен в корзину");
    }

    private async void Favorite_Click(object sender, RoutedEventArgs e)
    {
        if (!Ui.RequireLogin()) return;
        var id = (int)((Button)sender).Tag;
        if (await Ui.RunAsync(() => ApiClient.AddToFavoritesAsync(id)))
            Ui.Info("Товар добавлен в избранное");
    }
}
