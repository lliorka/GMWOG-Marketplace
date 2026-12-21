using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace Marketplace.Wpf.Services;

/// <summary>Навигация между страницами главного окна.</summary>
public static class Navigator
{
    private static Frame? _frame;

    public static void Init(Frame frame) => _frame = frame;

    public static void Go(Page page) => _frame?.Navigate(page);

    public static void Back()
    {
        if (_frame?.CanGoBack == true) _frame.GoBack();
    }
}

/// <summary>Общие помощники для окон и страниц.</summary>
public static class Ui
{
    public static void Error(string message) =>
        MessageBox.Show(message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);

    public static void Info(string message) =>
        MessageBox.Show(message, "GMWOG", MessageBoxButton.OK, MessageBoxImage.Information);

    public static bool Confirm(string message) =>
        MessageBox.Show(message, "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    /// <summary>Выполняет запрос к API и показывает ошибку, если что-то пошло не так.</summary>
    public static async Task<bool> RunAsync(Func<Task> action)
    {
        try
        {
            await action();
            return true;
        }
        catch (ApiException ex)
        {
            Error(ex.Message);
            return false;
        }
    }

    /// <summary>Если пользователь не вошёл — предлагает перейти ко входу.</summary>
    public static bool RequireLogin()
    {
        if (Session.IsAuthenticated) return true;
        if (Confirm("Это действие доступно только после входа. Перейти ко входу?"))
            Navigator.Go(new Pages.LoginPage());
        return false;
    }

    /// <summary>Принимает и запятую, и точку как разделитель дробной части.</summary>
    public static bool TryParseDecimal(string? text, out decimal value) =>
        decimal.TryParse((text ?? "").Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out value);
}
