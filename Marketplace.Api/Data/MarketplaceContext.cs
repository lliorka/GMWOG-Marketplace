using Marketplace.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Data;

/// <summary>
/// Контекст EF Core. Схема БД создаётся скриптом Database/marketplace.sql (database-first),
/// здесь только описывается соответствие классов и таблиц.
/// </summary>
public class MarketplaceContext(DbContextOptions<MarketplaceContext> options) : DbContext(options)
{
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<PickupPoint> PickupPoints => Set<PickupPoint>();
    public DbSet<DeliveryMethod> DeliveryMethods => Set<DeliveryMethod>();
    public DbSet<OrderStatus> OrderStatuses => Set<OrderStatus>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Role>(e =>
        {
            e.ToTable("Roles");
            e.HasKey(x => x.RoleId);
            e.Property(x => x.RoleId).ValueGeneratedNever();
        });

        b.Entity<User>(e =>
        {
            e.ToTable("Users");
            e.HasKey(x => x.UserId);
            e.HasIndex(x => x.Login).IsUnique();
            e.HasOne(x => x.Role).WithMany().HasForeignKey(x => x.RoleId);
        });

        b.Entity<Category>(e =>
        {
            e.ToTable("Categories");
            e.HasKey(x => x.CategoryId);
        });

        b.Entity<Product>(e =>
        {
            e.ToTable("Products");
            e.HasKey(x => x.ProductId);
            e.Property(x => x.Price).HasPrecision(10, 2);
            // Оптимистичная блокировка остатков: если два заказа одновременно
            // спишут один и тот же товар, второй получит конфликт, а не уйдёт в минус.
            e.Property(x => x.StockQuantity).IsConcurrencyToken();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSDATETIME()");

            e.HasMany(x => x.Categories)
             .WithMany(c => c.Products)
             .UsingEntity<Dictionary<string, object>>(
                 "ProductCategories",
                 r => r.HasOne<Category>().WithMany().HasForeignKey("CategoryId"),
                 l => l.HasOne<Product>().WithMany().HasForeignKey("ProductId"),
                 j =>
                 {
                     j.ToTable("ProductCategories");
                     j.HasKey("ProductId", "CategoryId");
                 });
        });

        b.Entity<Review>(e =>
        {
            e.ToTable("Reviews");
            e.HasKey(x => x.ReviewId);
            e.HasOne(x => x.Product).WithMany(p => p.Reviews).HasForeignKey(x => x.ProductId);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        b.Entity<CartItem>(e =>
        {
            e.ToTable("CartItems");
            e.HasKey(x => new { x.UserId, x.ProductId });
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        });

        b.Entity<Favorite>(e =>
        {
            e.ToTable("Favorites");
            e.HasKey(x => new { x.UserId, x.ProductId });
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        });

        b.Entity<PickupPoint>(e =>
        {
            e.ToTable("PickupPoints");
            e.HasKey(x => x.PickupPointId);
        });

        b.Entity<DeliveryMethod>(e =>
        {
            e.ToTable("DeliveryMethods");
            e.HasKey(x => x.DeliveryMethodId);
            e.Property(x => x.DeliveryMethodId).ValueGeneratedNever();
        });

        b.Entity<OrderStatus>(e =>
        {
            e.ToTable("OrderStatuses");
            e.HasKey(x => x.OrderStatusId);
            e.Property(x => x.OrderStatusId).ValueGeneratedNever();
        });

        b.Entity<Order>(e =>
        {
            e.ToTable("Orders", t => t.HasCheckConstraint("CK_Orders_Delivery",
                "(DeliveryMethodId = 1 AND DeliveryAddress IS NOT NULL AND PickupPointId IS NULL) OR " +
                "(DeliveryMethodId = 2 AND PickupPointId IS NOT NULL AND DeliveryAddress IS NULL)"));
            e.HasKey(x => x.OrderId);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
            e.HasOne(x => x.DeliveryMethod).WithMany().HasForeignKey(x => x.DeliveryMethodId);
            e.HasOne(x => x.PickupPoint).WithMany().HasForeignKey(x => x.PickupPointId);
            e.HasOne(x => x.OrderStatus).WithMany().HasForeignKey(x => x.OrderStatusId);
        });

        b.Entity<OrderItem>(e =>
        {
            e.ToTable("OrderItems");
            e.HasKey(x => new { x.OrderId, x.ProductId });
            e.Property(x => x.UnitPrice).HasPrecision(10, 2);
            e.HasOne(x => x.Order).WithMany(o => o.Items).HasForeignKey(x => x.OrderId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
