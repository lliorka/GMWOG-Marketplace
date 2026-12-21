using Marketplace.Api.Services;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController(CategoryService categories) : ControllerBase
{
    [HttpGet]
    public Task<List<CategoryDto>> GetAll() => categories.GetAllAsync();

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    public Task<CategoryDto> Create(CategoryEditRequest request) => categories.CreateAsync(request);

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public Task<CategoryDto> Update(int id, CategoryEditRequest request) => categories.UpdateAsync(id, request);
}

[ApiController]
[Route("api/pickup-points")]
public class PickupPointsController(PickupPointService points) : ControllerBase
{
    /// <summary>Активные ПВЗ. Закрытые видит только администратор (includeInactive=true).</summary>
    [HttpGet]
    public Task<List<PickupPointDto>> GetAll([FromQuery] bool includeInactive = false) =>
        points.GetAllAsync(includeInactive && User.IsInRole(RoleNames.Admin));

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    public Task<PickupPointDto> Create(PickupPointEditRequest request) => points.CreateAsync(request);

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public Task<PickupPointDto> Update(int id, PickupPointEditRequest request) => points.UpdateAsync(id, request);
}

[ApiController]
[Route("api/reviews")]
[Authorize(Roles = RoleNames.Admin)]
public class ReviewsController(ReviewService reviews) : ControllerBase
{
    /// <summary>Последние отзывы по всем товарам — для модерации.</summary>
    [HttpGet]
    public Task<List<ReviewDto>> GetLatest([FromQuery] int take = 200) => reviews.GetLatestAsync(Math.Clamp(take, 1, 1000));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await reviews.DeleteAsync(id);
        return NoContent();
    }
}
