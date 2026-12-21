using System.Windows;
using System.Windows.Controls;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Models;
using Marketplace.Wpf.Services;
using Marketplace.Wpf.Windows;

namespace Marketplace.Wpf.Pages;

public partial class ProductPage : Page
{
    private readonly int _productId;
    private ProductDto? _product;

    public ProductPage(int productId)
    {
        InitializeComponent();
        _productId = productId;

        RatingBox.ItemsSource = new List<Option<int>>
        {
            new(5, "★★★★★ 5"),
            new(4, "★★★★ 4"),
            new(3, "★★★ 3"),
            new(2, "★★ 2"),
            new(1, "★ 1")
        };
        RatingBox.SelectedIndex = 0;

        var auth = Session.IsAuthenticated;
        ReviewForm.Visibility = auth ? Visibility.Visible : Visibility.Collapsed;
        GuestReviewHint.Visibility = auth ? Visibility.Collapsed : Visibility.Visible;
        EditButton.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;

        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await Ui.RunAsync(async () =>
        {
            _product = await ApiClient.GetProductAsync(_productId);
            var reviews = await ApiClient.GetReviewsAsync(_productId);
            foreach (var r in reviews) r.CanDelete = Session.IsAdmin;
            ShowProduct(_product, reviews);
        });
    }

    private void ShowProduct(ProductDto p, List<ReviewDto> reviews)
    {
        ProductImage.Source = ImageStorage.Load(p.ImagePath);
        NameText.Text = p.Name;
        CategoriesText.Text = p.CategoriesText;
        RatingText.Text = p.RatingText;
        PriceText.Text = $"{p.Price:N2} ₽";
        PackText.Text = p.PackText;
        AvailabilityText.Text = p.AvailabilityText;
        AvailabilityText.Foreground = p.CanBuy
            ? (System.Windows.Media.Brush)FindResource("SuccessBrush")
            : (System.Windows.Media.Brush)FindResource("DangerBrush");
        DescriptionText.Text = p.Description ?? "";

        AddToCartButton.IsEnabled = p.CanBuy;
        BuyNowButton.IsEnabled = p.CanBuy;

        ReviewsHeader.Text = $"Отзывы ({reviews.Count})";
        ReviewsList.ItemsSource = reviews;
    }

    private bool TryGetQuantity(out int quantity)
    {
        if (!int.TryParse(QuantityBox.Text, out quantity) || quantity <= 0)
        {
            Ui.Error("Введите количество — целое число больше нуля");
            return false;
        }
        if (_product != null && quantity > _product.StockQuantity)
        {
            Ui.Error($"На складе только {_product.StockQuantity} шт.");
            return false;
        }
        return true;
    }

    private async void AddToCart_Click(object sender, RoutedEventArgs e)
    {
        if (!Ui.RequireLogin() || !TryGetQuantity(out var quantity)) return;
        if (await Ui.RunAsync(() => ApiClient.AddToCartAsync(_productId, quantity)))
            Ui.Info("Товар добавлен в корзину");
    }

    private void BuyNow_Click(object sender, RoutedEventArgs e)
    {
        if (_product == null || !Ui.RequireLogin() || !TryGetQuantity(out var quantity)) return;
        Navigator.Go(new CheckoutPage(_product, quantity));
    }

    private async void Favorite_Click(object sender, RoutedEventArgs e)
    {
        if (!Ui.RequireLogin()) return;
        if (await Ui.RunAsync(() => ApiClient.AddToFavoritesAsync(_productId)))
            Ui.Info("Товар добавлен в избранное");
    }

    private async void SendReview_Click(object sender, RoutedEventArgs e)
    {
        var rating = (RatingBox.SelectedItem as Option<int>)?.Value ?? 0;
        if (rating == 0)
        {
            Ui.Error("Выберите оценку");
            return;
        }

        var ok = await Ui.RunAsync(() => ApiClient.AddReviewAsync(_productId, new ReviewCreateRequest
        {
            Rating = rating,
            Comment = CommentBox.Text
        }));
        if (ok)
        {
            CommentBox.Text = "";
            await LoadAsync();
        }
    }

    private async void DeleteReview_Click(object sender, RoutedEventArgs e)
    {
        var reviewId = (int)((Button)sender).Tag;
        if (!Ui.Confirm("Удалить этот отзыв?")) return;
        if (await Ui.RunAsync(() => ApiClient.DeleteReviewAsync(reviewId)))
            await LoadAsync();
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (_product == null) return;
        var window = new ProductEditWindow(_product) { Owner = Window.GetWindow(this) };
        if (window.ShowDialog() == true)
            await LoadAsync();
    }

    private void Back_Click(object sender, RoutedEventArgs e) => Navigator.Back();
}
