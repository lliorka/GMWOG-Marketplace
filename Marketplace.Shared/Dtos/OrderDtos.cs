using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Marketplace.Shared.Dtos;

public class PickupPointDto
{
    public int PickupPointId { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public string? WorkingHours { get; set; }
    public bool IsActive { get; set; }

    [JsonIgnore]
    public string DisplayText => $"{Name} — {Address}" + (string.IsNullOrWhiteSpace(WorkingHours) ? "" : $" ({WorkingHours})");
}

public class PickupPointEditRequest
{
    [Required(ErrorMessage = "Введите название ПВЗ")]
    [StringLength(100)]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Введите адрес ПВЗ")]
    [StringLength(300)]
    public string Address { get; set; } = "";

    [StringLength(100)]
    public string? WorkingHours { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>Оформление всей корзины.</summary>
public class CheckoutRequest
{
    public DeliveryType DeliveryType { get; set; }

    [StringLength(300)]
    public string? DeliveryAddress { get; set; }

    public int? PickupPointId { get; set; }
}

/// <summary>Покупка одного товара сразу, минуя корзину.</summary>
public class BuyNowRequest : CheckoutRequest
{
    public int ProductId { get; set; }

    [Range(1, 10_000, ErrorMessage = "Количество должно быть больше нуля")]
    public int Quantity { get; set; } = 1;
}

public class OrderItemDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string? ImagePath { get; set; }
    public int Quantity { get; set; }

    /// <summary>Цена на момент покупки.</summary>
    public decimal UnitPrice { get; set; }

    public decimal Total => UnitPrice * Quantity;
}

public class OrderDto
{
    public int OrderId { get; set; }
    public DateTime CreatedAt { get; set; }
    public int UserId { get; set; }
    public string UserLogin { get; set; } = "";
    public OrderStatusType Status { get; set; }
    public string StatusName { get; set; } = "";
    public DeliveryType DeliveryType { get; set; }
    public string DeliveryName { get; set; } = "";
    public string? DeliveryAddress { get; set; }
    public string? PickupPointName { get; set; }
    public string? PickupPointAddress { get; set; }
    public decimal Total { get; set; }
    public int ItemsCount { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();

    /// <summary>Куда приедет заказ — адрес или ПВЗ.</summary>
    [JsonIgnore]
    public string Destination => DeliveryType == DeliveryType.Courier
        ? $"Доставка: {DeliveryAddress}"
        : $"ПВЗ: {PickupPointName}, {PickupPointAddress}";
}

public class OrderStatusUpdateRequest
{
    public OrderStatusType Status { get; set; }
}
