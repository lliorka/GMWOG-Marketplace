using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using Marketplace.Wpf.Services;

namespace Marketplace.Wpf;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Русская культура для форматов дат и денег в привязках ({0:N2}, dd.MM.yyyy).
        var culture = new CultureInfo("ru-RU");
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(culture.IetfLanguageTag)));

        DispatcherUnhandledException += OnUnhandledException;
        base.OnStartup(e);
    }

    private static void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Ui.Error(e.Exception is ApiException ? e.Exception.Message : "Непредвиденная ошибка: " + e.Exception.Message);
        e.Handled = true;
    }
}
