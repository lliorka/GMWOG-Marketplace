using System.Windows;

namespace Marketplace.Wpf.Windows;

/// <summary>Простое окно «введите значение».</summary>
public partial class InputDialog : Window
{
    private InputDialog(string title, string prompt, string value)
    {
        InitializeComponent();
        Title = title;
        PromptText.Text = prompt;
        ValueBox.Text = value;
        Loaded += (_, _) =>
        {
            ValueBox.Focus();
            ValueBox.SelectAll();
        };
    }

    /// <summary>Возвращает введённый текст или null, если нажали «Отмена».</summary>
    public static string? Ask(Window? owner, string title, string prompt, string value = "")
    {
        var dialog = new InputDialog(title, prompt, value) { Owner = owner };
        return dialog.ShowDialog() == true ? dialog.ValueBox.Text.Trim() : null;
    }

    private void Ok_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
