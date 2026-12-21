using System.Windows;
using System.Windows.Controls;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Services;

namespace Marketplace.Wpf.Views;

/// <summary>Модерация отзывов. Удалить отзыв можно и прямо на странице товара.</summary>
public partial class AdminReviewsView : UserControl
{
    public AdminReviewsView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await Ui.RunAsync(async () => ReviewsGrid.ItemsSource = await ApiClient.GetLatestReviewsAsync());
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (ReviewsGrid.SelectedItem is not ReviewDto review)
        {
            Ui.Error("Выберите отзыв в таблице");
            return;
        }
        if (!Ui.Confirm($"Удалить отзыв пользователя {review.UserLogin} о товаре «{review.ProductName}»?")) return;

        if (await Ui.RunAsync(() => ApiClient.DeleteReviewAsync(review.ReviewId)))
            await LoadAsync();
    }
}
