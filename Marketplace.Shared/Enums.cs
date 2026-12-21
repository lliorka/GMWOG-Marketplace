namespace Marketplace.Shared;

/// <summary>Значения совпадают с OrderStatuses.OrderStatusId в БД.</summary>
public enum OrderStatusType
{
    Created = 1,
    Processing = 2,
    InDelivery = 3,
    ReadyForPickup = 4,
    Received = 5,
    Cancelled = 6
}

/// <summary>Значения совпадают с DeliveryMethods.DeliveryMethodId в БД.</summary>
public enum DeliveryType
{
    Courier = 1,
    Pickup = 2
}

public static class RoleNames
{
    public const string User = "User";
    public const string Admin = "Admin";
}
