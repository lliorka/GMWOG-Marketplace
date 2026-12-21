using System.Linq.Expressions;
using Marketplace.Api.Data;
using Marketplace.Api.Middleware;
using Marketplace.Api.Models;
using Marketplace.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Services;

public class ProductService(MarketplaceContext db)
{
    /// <summary>
    /// Проекция товара в DTO. Средняя оценка считается в SQL из всех отзывов.
    /// Используется также в избранном.
    /// </summary>
    public static readonly Expression<Func<Product, ProductDto>> ToDto = p => new ProductDto
    {
        ProductId = p.ProductId,
        Name = p.Name,
        Description = p.Description,
        Price = p.Price,
        ImagePath = p.ImagePath,
        StockQuantity = p.StockQuantity,
        PackSize = p.PackSize,
        IsAvailable = p.IsAvailable,
        AverageRating = p.Reviews.Average(r => (double?)r.Rating),
        ReviewsCount = p.Reviews.Count(),
        Categories = p.Categories
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto { CategoryId = c.CategoryId, Name = c.Name })
            .ToList()
    };

    public async Task<List<ProductDto>> GetAllAsync(ProductQuery q)
    {
        IQueryable<Product> query = db.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var search = q.Search.Trim();
            query = query.Where(p => p.Name.Contains(search));
        }

        if (q.CategoryId is > 0)
            query = query.Where(p => p.Categories.Any(c => c.CategoryId == q.CategoryId));

        if (q.MinPrice.HasValue)
            query = query.Where(p => p.Price >= q.MinPrice.Value);

        if (q.MaxPrice.HasValue)
            query = query.Where(p => p.Price <= q.MaxPrice.Value);

        if (q.OnlyAvailable)
            query = query.Where(p => p.IsAvailable && p.StockQuantity > 0);

        query = q.Sort switch
        {
            "price_asc" => query.OrderBy(p => p.Price),
            "price_desc" => query.OrderByDescending(p => p.Price),
            "rating" => query.OrderByDescending(p => p.Reviews.Average(r => (double?)r.Rating) ?? 0),
            _ => query.OrderBy(p => p.Name)
        };

        return await query.Select(ToDto).ToListAsync();
    }

    public async Task<ProductDto> GetByIdAsync(int id) =>
        await db.Products.AsNoTracking().Where(p => p.ProductId == id).Select(ToDto).FirstOrDefaultAsync()
        ?? throw AppException.NotFound("Товар не найден");

    public async Task<ProductDto> CreateAsync(ProductEditRequest request)
    {
        var product = new Product { CreatedAt = DateTime.Now };
        await ApplyAsync(product, request);
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return await GetByIdAsync(product.ProductId);
    }

    public async Task<ProductDto> UpdateAsync(int id, ProductEditRequest request)
    {
        var product = await db.Products.Include(p => p.Categories).FirstOrDefaultAsync(p => p.ProductId == id)
                      ?? throw AppException.NotFound("Товар не найден");
        await ApplyAsync(product, request);
        await db.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public async Task SetStockAsync(int id, int stock)
    {
        if (stock < 0) throw new AppException("Остаток не может быть отрицательным");
        var product = await FindAsync(id);
        product.StockQuantity = stock;
        await db.SaveChangesAsync();
    }

    public async Task SetAvailabilityAsync(int id, bool isAvailable)
    {
        var product = await FindAsync(id);
        product.IsAvailable = isAvailable;
        await db.SaveChangesAsync();
    }

    private async Task<Product> FindAsync(int id) =>
        await db.Products.FindAsync(id) ?? throw AppException.NotFound("Товар не найден");

    private async Task ApplyAsync(Product product, ProductEditRequest r)
    {
        var categoryIds = r.CategoryIds.Distinct().ToList();
        if (categoryIds.Count == 0)
            throw new AppException("Выберите хотя бы одну категорию");

        var categories = await db.Categories.Where(c => categoryIds.Contains(c.CategoryId)).ToListAsync();
        if (categories.Count != categoryIds.Count)
            throw new AppException("Указана несуществующая категория");

        product.Name = r.Name.Trim();
        product.Description = string.IsNullOrWhiteSpace(r.Description) ? null : r.Description.Trim();
        product.Price = r.Price;
        product.ImagePath = string.IsNullOrWhiteSpace(r.ImagePath) ? null : r.ImagePath.Trim();
        product.StockQuantity = r.StockQuantity;
        product.PackSize = r.PackSize;
        product.IsAvailable = r.IsAvailable;

        // Синхронизируем связи товар-категория: убираем лишние, добавляем новые.
        product.Categories.RemoveAll(c => !categoryIds.Contains(c.CategoryId));
        foreach (var category in categories.Where(c => product.Categories.All(pc => pc.CategoryId != c.CategoryId)))
            product.Categories.Add(category);
    }
}
