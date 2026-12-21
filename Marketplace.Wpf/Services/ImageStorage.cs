using System.IO;
using System.Windows.Media.Imaging;

namespace Marketplace.Wpf.Services;

/// <summary>
/// Фото товаров хранятся в папке Images проекта (и копируются рядом с exe).
/// В БД лежит только имя файла.
/// </summary>
public static class ImageStorage
{
    public const string FolderName = "Images";
    public const string Placeholder = "no-image.png";

    public static string OutputFolder => Path.Combine(AppContext.BaseDirectory, FolderName);

    public static BitmapImage? Load(string? fileName)
    {
        var path = Path.Combine(OutputFolder, string.IsNullOrWhiteSpace(fileName) ? Placeholder : fileName);
        if (!File.Exists(path))
            path = Path.Combine(OutputFolder, Placeholder);
        if (!File.Exists(path))
            return null;

        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri(path, UriKind.Absolute);
            image.CacheOption = BitmapCacheOption.OnLoad; // не держим файл открытым
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Копирует выбранную админом картинку в Images рядом с exe и, если найдена,
    /// в папку Images исходного проекта — чтобы файл попал в репозиторий.
    /// Возвращает имя файла для записи в БД.
    /// </summary>
    public static string Import(string sourcePath)
    {
        var fileName = Path.GetFileName(sourcePath);

        Directory.CreateDirectory(OutputFolder);
        var target = Path.Combine(OutputFolder, fileName);
        if (!string.Equals(Path.GetFullPath(sourcePath), Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase))
            File.Copy(sourcePath, target, overwrite: true);

        var projectFolder = FindProjectImagesFolder();
        if (projectFolder != null)
        {
            var projectTarget = Path.Combine(projectFolder, fileName);
            if (!string.Equals(Path.GetFullPath(sourcePath), Path.GetFullPath(projectTarget), StringComparison.OrdinalIgnoreCase))
                File.Copy(sourcePath, projectTarget, overwrite: true);
        }

        return fileName;
    }

    /// <summary>Поднимаемся от bin\Debug\... до папки с .csproj.</summary>
    private static string? FindProjectImagesFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (dir.GetFiles("Marketplace.Wpf.csproj").Length > 0)
                return Directory.CreateDirectory(Path.Combine(dir.FullName, FolderName)).FullName;
            dir = dir.Parent;
        }
        return null;
    }
}
