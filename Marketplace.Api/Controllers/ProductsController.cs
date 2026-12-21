using Marketplace.Api.Services;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController(ProductService products, ReviewService reviews) : ControllerBase
{
    /// <summary>Каталог: поиск по названию, фильтр по категории и цене, сортировка. Доступно гостям.</summary>
    [HttpGet]
    public Task<List<ProductDto>> GetAll([FromQuery] ProductQuery query) => products.GetAllAsync(query);

    [HttpGet("{id:int}")]
    public Task<ProductDto> Get(int id) => products.GetByIdAsync(id);

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ProductDto>> Create(ProductEditRequest request)
    {
        var product = await products.CreateAsync(request);
        return CreatedAtAction(nameof(Get), new { id = product.ProductId }, product);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public Task<ProductDto> Update(int id, ProductEditRequest request) => products.UpdateAsync(id, request);

    [HttpPatch("{id:int}/stock")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> SetStock(int id, StockUpdateRequest request)
    {
        await products.SetStockAsync(id, request.StockQuantity);
        return NoContent();
    }

    [HttpPatch("{id:int}/availability")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> SetAvailability(int id, AvailabilityUpdateRequest request)
    {
        await products.SetAvailabilityAsync(id, request.IsAvailable);
        return NoContent();
    }

    /// <summary>Отзывы о товаре — читать могут все.</summary>
    [HttpGet("{id:int}/reviews")]
    public Task<List<ReviewDto>> GetReviews(int id) => reviews.GetForProductAsync(id);

    /// <summary>Оставить (или обновить свой) отзыв — только после входа.</summary>
    [HttpPost("{id:int}/reviews")]
    [Authorize]
    public Task<ReviewDto> AddReview(int id, ReviewCreateRequest request) =>
        reviews.AddOrUpdateAsync(User.GetUserId(), id, request);
}
