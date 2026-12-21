using Marketplace.Api.Data;
using Marketplace.Api.Middleware;
using Marketplace.Api.Models;
using Marketplace.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Services;

public class CategoryService(MarketplaceContext db)
{
    public Task<List<CategoryDto>> GetAllAsync() =>
        db.Categories.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto { CategoryId = c.CategoryId, Name = c.Name })
            .ToListAsync();

    public async Task<CategoryDto> CreateAsync(CategoryEditRequest request)
    {
        var name = request.Name.Trim();
        await EnsureUniqueAsync(name, null);
        var category = new Category { Name = name };
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        return new CategoryDto { CategoryId = category.CategoryId, Name = category.Name };
    }

    public async Task<CategoryDto> UpdateAsync(int id, CategoryEditRequest request)
    {
        var category = await db.Categories.FindAsync(id) ?? throw AppException.NotFound("Категория не найдена");
        var name = request.Name.Trim();
        await EnsureUniqueAsync(name, id);
        category.Name = name;
        await db.SaveChangesAsync();
        return new CategoryDto { CategoryId = category.CategoryId, Name = category.Name };
    }

    private async Task EnsureUniqueAsync(string name, int? exceptId)
    {
        if (await db.Categories.AnyAsync(c => c.Name == name && c.CategoryId != exceptId))
            throw AppException.Conflict("Категория с таким названием уже есть");
    }
}

public class PickupPointService(MarketplaceContext db)
{
    public Task<List<PickupPointDto>> GetAllAsync(bool includeInactive) =>
        db.PickupPoints.AsNoTracking()
            .Where(p => includeInactive || p.IsActive)
            .OrderBy(p => p.Name)
            .Select(p => new PickupPointDto
            {
                PickupPointId = p.PickupPointId,
                Name = p.Name,
                Address = p.Address,
                WorkingHours = p.WorkingHours,
                IsActive = p.IsActive
            })
            .ToListAsync();

    public async Task<PickupPointDto> CreateAsync(PickupPointEditRequest request)
    {
        var point = new PickupPoint();
        Apply(point, request);
        db.PickupPoints.Add(point);
        await db.SaveChangesAsync();
        return ToDto(point);
    }

    public async Task<PickupPointDto> UpdateAsync(int id, PickupPointEditRequest request)
    {
        var point = await db.PickupPoints.FindAsync(id) ?? throw AppException.NotFound("ПВЗ не найден");
        Apply(point, request);
        await db.SaveChangesAsync();
        return ToDto(point);
    }

    // ПВЗ не удаляются физически, а отключаются (IsActive = false),
    // чтобы старые заказы продолжали ссылаться на существующую запись.
    private static void Apply(PickupPoint p, PickupPointEditRequest r)
    {
        p.Name = r.Name.Trim();
        p.Address = r.Address.Trim();
        p.WorkingHours = string.IsNullOrWhiteSpace(r.WorkingHours) ? null : r.WorkingHours.Trim();
        p.IsActive = r.IsActive;
    }

    private static PickupPointDto ToDto(PickupPoint p) => new()
    {
        PickupPointId = p.PickupPointId,
        Name = p.Name,
        Address = p.Address,
        WorkingHours = p.WorkingHours,
        IsActive = p.IsActive
    };
}

public class ReviewService(MarketplaceContext db)
{
    private IQueryable<ReviewDto> Query() =>
        db.Reviews.AsNoTracking()
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReviewDto
            {
                ReviewId = r.ReviewId,
                ProductId = r.ProductId,
                ProductName = r.Product.Name,
                UserId = r.UserId,
                UserLogin = r.User.Login,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt
            });

    public Task<List<ReviewDto>> GetForProductAsync(int productId) =>
        Query().Where(r => r.ProductId == productId).ToListAsync();

    public Task<List<ReviewDto>> GetLatestAsync(int take) =>
        Query().Take(take).ToListAsync();

    /// <summary>Один отзыв на товар от пользователя: повторная отправка обновляет его.</summary>
    public async Task<ReviewDto> AddOrUpdateAsync(int userId, int productId, ReviewCreateRequest request)
    {
        if (!await db.Products.AnyAsync(p => p.ProductId == productId))
            throw AppException.NotFound("Товар не найден");

        var review = await db.Reviews.FirstOrDefaultAsync(r => r.ProductId == productId && r.UserId == userId);
        if (review == null)
        {
            review = new Review { ProductId = productId, UserId = userId };
            db.Reviews.Add(review);
        }

        review.Rating = request.Rating;
        review.Comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();
        review.CreatedAt = DateTime.Now;
        await db.SaveChangesAsync();

        return await Query().FirstAsync(r => r.ReviewId == review.ReviewId);
    }

    public async Task DeleteAsync(int reviewId)
    {
        var review = await db.Reviews.FindAsync(reviewId) ?? throw AppException.NotFound("Отзыв не найден");
        db.Reviews.Remove(review);
        await db.SaveChangesAsync();
    }
}
