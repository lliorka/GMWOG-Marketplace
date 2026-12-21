namespace Marketplace.Wpf.Models;

/// <summary>Категория с галочкой — для выбора категорий товара в окне редактирования.</summary>
public class CategoryCheck
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = "";
    public bool IsChecked { get; set; }
}

/// <summary>Элемент выпадающего списка «значение + подпись».</summary>
public class Option<T>(T value, string text)
{
    public T Value { get; } = value;
    public string Text { get; } = text;
    public override string ToString() => Text;
}
