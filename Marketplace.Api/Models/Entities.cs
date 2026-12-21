namespace Marketplace.Api.Models;

// Классы сущностей соответствуют таблицам из Database/marketplace.sql.

public class Role
{
    public int RoleId { get; set; }
    public string Name { get; set; } = "";
}

public class User
{
    public int UserId { get; set; }
    public string Login { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public int RoleId { get; set; }
    public DateTime CreatedAt { get; set; }

    public Role Role { get; set; } = null!;
}

public class Category
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = "";

    public List<Product> Products { get; set; } = new();
}

public class Product
{
    public int ProductId { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? ImagePath { get; set; }
    public int StockQuantity { get; set; }
    public int? PackSize { get; set; }
    public bool IsAvailable { get; set; }
    public DateTime CreatedAt { get; set; }

    public List<Category> Categories { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
}

public class Review
{
    public int ReviewId { get; set; }
    public int ProductId { get; set; }
    public int UserId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }

    public Product Product { get; set; } = null!;
    public User User { get; set; } = null!;
}

public class CartItem
{
    public int UserId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }

    public Product Product { get; set; } = null!;
}

public class Favorite
{
    public int UserId { get; set; }
    public int ProductId { get; set; }
    public DateTime AddedAt { get; set; }

    public Product Product { get; set; } = null!;
}

public class PickupPoint
{
    public int PickupPointId { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public string? WorkingHours { get; set; }
    public bool IsActive { get; set; }
}

public class DeliveryMethod
{
    public int DeliveryMethodId { get; set; }
    public string Name { get; set; } = "";
}

public class OrderStatus
{
    public int OrderStatusId { get; set; }
    public string Name { get; set; } = "";
}

public class Order
{
    public int OrderId { get; set; }
    public int UserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public int DeliveryMethodId { get; set; }
    public string? DeliveryAddress { get; set; }
    public int? PickupPointId { get; set; }
    public int OrderStatusId { get; set; }

    public User User { get; set; } = null!;
    public DeliveryMethod DeliveryMethod { get; set; } = null!;
    public PickupPoint? PickupPoint { get; set; }
    public OrderStatus OrderStatus { get; set; } = null!;
    public List<OrderItem> Items { get; set; } = new();
}

public class OrderItem
{
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    public Order Order { get; set; } = null!;
    public Product Product { get; set; } = null!;
}
