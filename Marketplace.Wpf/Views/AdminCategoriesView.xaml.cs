using System.Windows;
using System.Windows.Controls;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Services;

namespace Marketplace.Wpf.Views;

public partial class AdminCategoriesView : UserControl
{
    public AdminCategoriesView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await Ui.RunAsync(async () => CategoriesList.ItemsSource = await ApiClient.GetCategoriesAsync());
    }

    private void CategoriesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CategoriesList.SelectedItem is CategoryDto category)
            NameBox.Text = category.Name;
    }

    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        if (name.Length == 0)
        {
            Ui.Error("Введите название категории");
            return;
        }

        if (await Ui.RunAsync(() => ApiClient.CreateCategoryAsync(name)))
        {
            NameBox.Text = "";
            await LoadAsync();
        }
    }

    private async void Rename_Click(object sender, RoutedEventArgs e)
    {
        if (CategoriesList.SelectedItem is not CategoryDto category)
        {
            Ui.Error("Выберите категорию в списке");
            return;
        }

        var name = NameBox.Text.Trim();
        if (name.Length == 0)
        {
            Ui.Error("Введите название категории");
            return;
        }

        if (await Ui.RunAsync(() => ApiClient.UpdateCategoryAsync(category.CategoryId, name)))
            await LoadAsync();
    }
}
