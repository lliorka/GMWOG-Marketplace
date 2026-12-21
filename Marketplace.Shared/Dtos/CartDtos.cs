using System.ComponentModel.DataAnnotations;

namespace Marketplace.Shared.Dtos;

public class CartItemDto
{
    public int ProductId { get; set; }
    public string Name { get; set; } = "";
    public string? ImagePath { get; set; }
    public decimal Price { get; set; }
    public int Quantity { get; set; }
    public int StockQuantity { get; set; }
    public bool IsAvailable { get; set; }

    public bool CanBuy => IsAvailable && StockQuantity >= Quantity;
    public decimal Total => Price * Quantity;
}

public class CartDto
{
    public List<CartItemDto> Items { get; set; } = new();
    public decimal Total => Items.Sum(i => i.Total);
}

public class AddToCartRequest
{
    public int ProductId { get; set; }

    [Range(1, 10_000, ErrorMessage = "Количество должно быть больше нуля")]
    public int Quantity { get; set; } = 1;
}

public class QuantityUpdateRequest
{
    [Range(1, 10_000, ErrorMessage = "Количество должно быть больше нуля")]
    public int Quantity { get; set; }
}
