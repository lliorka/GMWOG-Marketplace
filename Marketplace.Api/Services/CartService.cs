using Marketplace.Api.Data;
using Marketplace.Api.Middleware;
using Marketplace.Api.Models;
using Marketplace.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Services;

public class CartService(MarketplaceContext db)
{
    public async Task<CartDto> GetAsync(int userId)
    {
        var items = await db.CartItems.AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.Product.Name)
            .Select(c => new CartItemDto
            {
                ProductId = c.ProductId,
                Name = c.Product.Name,
                ImagePath = c.Product.ImagePath,
                Price = c.Product.Price,
                Quantity = c.Quantity,
                StockQuantity = c.Product.StockQuantity,
                IsAvailable = c.Product.IsAvailable
            })
            .ToListAsync();

        return new CartDto { Items = items };
    }

    public async Task AddAsync(int userId, int productId, int quantity)
    {
        if (quantity <= 0) throw new AppException("Количество должно быть больше нуля");

        var product = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.ProductId == productId)
                      ?? throw AppException.NotFound("Товар не найден");
        if (!product.IsAvailable || product.StockQuantity == 0)
            throw new AppException($"Товар «{product.Name}» сейчас нельзя купить");

        var item = await db.CartItems.FindAsync(userId, productId);
        var newQuantity = (item?.Quantity ?? 0) + quantity;
        if (newQuantity > product.StockQuantity)
            throw new AppException($"На складе только {product.StockQuantity} шт. товара «{product.Name}»");

        if (item == null)
            db.CartItems.Add(new CartItem { UserId = userId, ProductId = productId, Quantity = newQuantity });
        else
            item.Quantity = newQuantity;

        await db.SaveChangesAsync();
    }

    public async Task UpdateQuantityAsync(int userId, int productId, int quantity)
    {
        if (quantity <= 0) throw new AppException("Количество должно быть больше нуля");

        var item = await db.CartItems.Include(c => c.Product)
                       .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId)
                   ?? throw AppException.NotFound("Товара нет в корзине");
        if (quantity > item.Product.StockQuantity)
            throw new AppException($"На складе только {item.Product.StockQuantity} шт.");

        item.Quantity = quantity;
        await db.SaveChangesAsync();
    }

    public async Task RemoveAsync(int userId, int productId)
    {
        var item = await db.CartItems.FindAsync(userId, productId);
        if (item == null) return;
        db.CartItems.Remove(item);
        await db.SaveChangesAsync();
    }
}

public class FavoriteService(MarketplaceContext db, CartService cart)
{
    public Task<List<ProductDto>> GetAsync(int userId) =>
        db.Favorites.AsNoTracking()
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.AddedAt)
            .Select(f => f.Product)
            .Select(ProductService.ToDto)
            .ToListAsync();

    public async Task AddAsync(int userId, int productId)
    {
        if (!await db.Products.AnyAsync(p => p.ProductId == productId))
            throw AppException.NotFound("Товар не найден");
        if (await db.Favorites.AnyAsync(f => f.UserId == userId && f.ProductId == productId))
            return;

        db.Favorites.Add(new Favorite { UserId = userId, ProductId = productId, AddedAt = DateTime.Now });
        await db.SaveChangesAsync();
    }

    public async Task RemoveAsync(int userId, int productId)
    {
        var favorite = await db.Favorites.FindAsync(userId, productId);
        if (favorite == null) return;
        db.Favorites.Remove(favorite);
        await db.SaveChangesAsync();
    }

    /// <summary>Переносит товар из избранного в корзину (1 шт.).</summary>
    public async Task MoveToCartAsync(int userId, int productId)
    {
        await cart.AddAsync(userId, productId, 1);
        await RemoveAsync(userId, productId);
    }
}
