using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Marketplace.Shared.Dtos;

public class CategoryDto
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = "";

    public override string ToString() => Name;
}

public class CategoryEditRequest
{
    [Required(ErrorMessage = "Введите название категории")]
    [StringLength(100)]
    public string Name { get; set; } = "";
}

public class ProductDto
{
    public int ProductId { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? ImagePath { get; set; }
    public int StockQuantity { get; set; }
    public int? PackSize { get; set; }
    public bool IsAvailable { get; set; }
    public double? AverageRating { get; set; }
    public int ReviewsCount { get; set; }
    public List<CategoryDto> Categories { get; set; } = new();

    /// <summary>Купить можно, только если товар доступен и есть на складе.</summary>
    public bool CanBuy => IsAvailable && StockQuantity > 0;

    // ---- Свойства для отображения в WPF (в JSON не передаются) ----

    [JsonIgnore]
    public string CategoriesText => string.Join(", ", Categories.Select(c => c.Name));

    [JsonIgnore]
    public string RatingText => AverageRating.HasValue
        ? $"★ {AverageRating.Value:0.0} ({ReviewsCount})"
        : "Нет оценок";

    [JsonIgnore]
    public string AvailabilityText => !IsAvailable
        ? "Недоступен для покупки"
        : StockQuantity > 0 ? $"В наличии: {StockQuantity} шт." : "Нет на складе";

    [JsonIgnore]
    public string PackText => PackSize.HasValue ? $"В упаковке: {PackSize} шт." : "";
}

public class ProductEditRequest
{
    [Required(ErrorMessage = "Введите название")]
    [StringLength(200)]
    public string Name { get; set; } = "";

    [StringLength(2000)]
    public string? Description { get; set; }

    [Range(0.01, 10_000_000, ErrorMessage = "Цена должна быть больше нуля")]
    public decimal Price { get; set; }

    [StringLength(260)]
    public string? ImagePath { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Остаток не может быть отрицательным")]
    public int StockQuantity { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Количество в упаковке должно быть больше нуля")]
    public int? PackSize { get; set; }

    public bool IsAvailable { get; set; } = true;

    public List<int> CategoryIds { get; set; } = new();
}

public class StockUpdateRequest
{
    [Range(0, int.MaxValue, ErrorMessage = "Остаток не может быть отрицательным")]
    public int StockQuantity { get; set; }
}

public class AvailabilityUpdateRequest
{
    public bool IsAvailable { get; set; }
}

/// <summary>Параметры поиска и фильтрации каталога (передаются в query string).</summary>
public class ProductQuery
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool OnlyAvailable { get; set; }

    /// <summary>name | price_asc | price_desc | rating</summary>
    public string? Sort { get; set; }
}
