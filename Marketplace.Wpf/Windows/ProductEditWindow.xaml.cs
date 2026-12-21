using System.Globalization;
using System.Windows;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Models;
using Marketplace.Wpf.Services;
using Microsoft.Win32;

namespace Marketplace.Wpf.Windows;

/// <summary>Добавление (product == null) или редактирование товара администратором.</summary>
public partial class ProductEditWindow : Window
{
    private readonly ProductDto? _product;
    private List<CategoryCheck> _categories = new();

    public ProductEditWindow(ProductDto? product)
    {
        InitializeComponent();
        _product = product;
        HeaderText.Text = product == null ? "Новый товар" : $"Товар #{product.ProductId}";

        if (product != null)
        {
            NameBox.Text = product.Name;
            DescriptionBox.Text = product.Description ?? "";
            PriceBox.Text = product.Price.ToString("0.##", CultureInfo.CurrentCulture);
            StockBox.Text = product.StockQuantity.ToString();
            PackBox.Text = product.PackSize?.ToString() ?? "";
            AvailableBox.IsChecked = product.IsAvailable;
            SetImage(product.ImagePath);
        }
        else
        {
            StockBox.Text = "0";
            SetImage(null);
        }

        Loaded += async (_, _) => await LoadCategoriesAsync();
    }

    private async Task LoadCategoriesAsync()
    {
        await Ui.RunAsync(async () =>
        {
            var selected = _product?.Categories.Select(c => c.CategoryId).ToHashSet() ?? new HashSet<int>();
            _categories = (await ApiClient.GetCategoriesAsync())
                .Select(c => new CategoryCheck { CategoryId = c.CategoryId, Name = c.Name, IsChecked = selected.Contains(c.CategoryId) })
                .ToList();
            CategoriesList.ItemsSource = _categories;
        });
    }

    private void SetImage(string? fileName)
    {
        ImageBox.Text = fileName ?? "";
        PreviewImage.Source = ImageStorage.Load(fileName);
    }

    private void PickImage_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выберите фото товара",
            Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp;*.gif"
        };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            SetImage(ImageStorage.Import(dialog.FileName));
        }
        catch (Exception ex)
        {
            Ui.Error("Не удалось скопировать файл: " + ex.Message);
        }
    }

    private void ClearImage_Click(object sender, RoutedEventArgs e) => SetImage(null);

    private ProductEditRequest? ReadForm()
    {
        if (string.IsNullOrWhiteSpace(NameBox.Text))
        {
            Ui.Error("Введите название товара");
            return null;
        }
        if (!Ui.TryParseDecimal(PriceBox.Text, out var price) || price <= 0)
        {
            Ui.Error("Цена должна быть числом больше нуля");
            return null;
        }
        if (!int.TryParse(StockBox.Text, out var stock) || stock < 0)
        {
            Ui.Error("Остаток на складе должен быть целым числом не меньше нуля");
            return null;
        }

        int? packSize = null;
        if (!string.IsNullOrWhiteSpace(PackBox.Text))
        {
            if (!int.TryParse(PackBox.Text, out var pack) || pack <= 0)
            {
                Ui.Error("Количество в упаковке должно быть целым числом больше нуля (или оставьте поле пустым)");
                return null;
            }
            packSize = pack;
        }

        var categoryIds = _categories.Where(c => c.IsChecked).Select(c => c.CategoryId).ToList();
        if (categoryIds.Count == 0)
        {
            Ui.Error("Выберите хотя бы одну категорию");
            return null;
        }

        return new ProductEditRequest
        {
            Name = NameBox.Text.Trim(),
            Description = DescriptionBox.Text.Trim(),
            Price = price,
            StockQuantity = stock,
            PackSize = packSize,
            IsAvailable = AvailableBox.IsChecked == true,
            ImagePath = string.IsNullOrWhiteSpace(ImageBox.Text) ? null : ImageBox.Text,
            CategoryIds = categoryIds
        };
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        var request = ReadForm();
        if (request == null) return;

        SaveButton.IsEnabled = false;
        var ok = await Ui.RunAsync(async () =>
        {
            if (_product == null)
                await ApiClient.CreateProductAsync(request);
            else
                await ApiClient.UpdateProductAsync(_product.ProductId, request);
        });
        SaveButton.IsEnabled = true;

        if (ok) DialogResult = true;
    }
}
