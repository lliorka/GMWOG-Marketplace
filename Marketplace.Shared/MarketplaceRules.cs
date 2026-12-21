namespace Marketplace.Shared;

/// <summary>Бизнес-правила, общие для API и WPF-клиента.</summary>
public static class MarketplaceRules
{
    /// <summary>Доставка по адресу доступна, если сумма заказа больше этого порога.</summary>
    public const decimal CourierMinTotal = 600m;

    public static bool IsCourierAllowed(decimal total) => total > CourierMinTotal;

    public static readonly IReadOnlyDictionary<OrderStatusType, string> StatusNames =
        new Dictionary<OrderStatusType, string>
        {
            [OrderStatusType.Created] = "Оформлен",
            [OrderStatusType.Processing] = "В обработке",
            [OrderStatusType.InDelivery] = "Передан в доставку",
            [OrderStatusType.ReadyForPickup] = "Готов к выдаче",
            [OrderStatusType.Received] = "Получен",
            [OrderStatusType.Cancelled] = "Отменён"
        };
}
