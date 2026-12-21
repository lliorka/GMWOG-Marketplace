using System.Globalization;
using System.Windows.Data;
using Marketplace.Wpf.Services;

namespace Marketplace.Wpf.Converters;

/// <summary>Имя файла из БД → картинка из папки Images.</summary>
public class ImagePathConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        ImageStorage.Load(value as string);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
