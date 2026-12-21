using System.Windows;
using System.Windows.Controls;
using Marketplace.Shared.Dtos;
using Marketplace.Wpf.Services;

namespace Marketplace.Wpf.Views;

public partial class AdminPickupPointsView : UserControl
{
    public AdminPickupPointsView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await Ui.RunAsync(async () => PointsGrid.ItemsSource = await ApiClient.GetPickupPointsAsync(includeInactive: true));
    }

    private void PointsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PointsGrid.SelectedItem is not PickupPointDto p) return;
        NameBox.Text = p.Name;
        AddressBox.Text = p.Address;
        HoursBox.Text = p.WorkingHours ?? "";
        ActiveBox.IsChecked = p.IsActive;
    }

    private PickupPointEditRequest? ReadForm()
    {
        if (string.IsNullOrWhiteSpace(NameBox.Text) || string.IsNullOrWhiteSpace(AddressBox.Text))
        {
            Ui.Error("Заполните название и адрес");
            return null;
        }
        return new PickupPointEditRequest
        {
            Name = NameBox.Text.Trim(),
            Address = AddressBox.Text.Trim(),
            WorkingHours = HoursBox.Text.Trim(),
            IsActive = ActiveBox.IsChecked == true
        };
    }

    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        var request = ReadForm();
        if (request == null) return;
        if (await Ui.RunAsync(() => ApiClient.CreatePickupPointAsync(request)))
        {
            Clear_Click(sender, e);
            await LoadAsync();
        }
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        if (PointsGrid.SelectedItem is not PickupPointDto point)
        {
            Ui.Error("Выберите ПВЗ в таблице");
            return;
        }
        var request = ReadForm();
        if (request == null) return;
        if (await Ui.RunAsync(() => ApiClient.UpdatePickupPointAsync(point.PickupPointId, request)))
            await LoadAsync();
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        PointsGrid.SelectedItem = null;
        NameBox.Text = "";
        AddressBox.Text = "";
        HoursBox.Text = "";
        ActiveBox.IsChecked = true;
    }
}
