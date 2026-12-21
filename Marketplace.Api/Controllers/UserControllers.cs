using Marketplace.Api.Services;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

[ApiController]
[Route("api/cart")]
[Authorize]
public class CartController(CartService cart) : ControllerBase
{
    [HttpGet]
    public Task<CartDto> Get() => cart.GetAsync(User.GetUserId());

    /// <summary>Добавить товар (если уже есть — количество увеличится).</summary>
    [HttpPost]
    public async Task<IActionResult> Add(AddToCartRequest request)
    {
        await cart.AddAsync(User.GetUserId(), request.ProductId, request.Quantity);
        return NoContent();
    }

    [HttpPut("{productId:int}")]
    public async Task<IActionResult> UpdateQuantity(int productId, QuantityUpdateRequest request)
    {
        await cart.UpdateQuantityAsync(User.GetUserId(), productId, request.Quantity);
        return NoContent();
    }

    [HttpDelete("{productId:int}")]
    public async Task<IActionResult> Remove(int productId)
    {
        await cart.RemoveAsync(User.GetUserId(), productId);
        return NoContent();
    }
}

[ApiController]
[Route("api/favorites")]
[Authorize]
public class FavoritesController(FavoriteService favorites) : ControllerBase
{
    [HttpGet]
    public Task<List<ProductDto>> Get() => favorites.GetAsync(User.GetUserId());

    [HttpPost("{productId:int}")]
    public async Task<IActionResult> Add(int productId)
    {
        await favorites.AddAsync(User.GetUserId(), productId);
        return NoContent();
    }

    [HttpDelete("{productId:int}")]
    public async Task<IActionResult> Remove(int productId)
    {
        await favorites.RemoveAsync(User.GetUserId(), productId);
        return NoContent();
    }

    [HttpPost("{productId:int}/to-cart")]
    public async Task<IActionResult> MoveToCart(int productId)
    {
        await favorites.MoveToCartAsync(User.GetUserId(), productId);
        return NoContent();
    }
}

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrdersController(OrderService orders) : ControllerBase
{
    /// <summary>История заказов. sort=desc — сначала новые, sort=asc — сначала старые.</summary>
    [HttpGet]
    public Task<List<OrderDto>> GetMy([FromQuery] string sort = "desc") =>
        orders.GetUserOrdersAsync(User.GetUserId(), newestFirst: sort != "asc");

    [HttpGet("{id:int}")]
    public Task<OrderDto> Get(int id) =>
        orders.GetAsync(id, User.GetUserId(), User.IsInRole(RoleNames.Admin));

    /// <summary>Оформить всю корзину.</summary>
    [HttpPost("checkout")]
    public Task<OrderDto> Checkout(CheckoutRequest request) =>
        orders.CheckoutCartAsync(User.GetUserId(), request);

    /// <summary>Купить один товар сразу.</summary>
    [HttpPost("buy-now")]
    public Task<OrderDto> BuyNow(BuyNowRequest request) =>
        orders.BuyNowAsync(User.GetUserId(), request);
}

[ApiController]
[Route("api/admin/orders")]
[Authorize(Roles = RoleNames.Admin)]
public class AdminOrdersController(OrderService orders) : ControllerBase
{
    [HttpGet]
    public Task<List<OrderDto>> GetAll([FromQuery] OrderStatusType? status, [FromQuery] string sort = "desc") =>
        orders.GetAllOrdersAsync(status, newestFirst: sort != "asc");

    [HttpPatch("{id:int}/status")]
    public Task<OrderDto> UpdateStatus(int id, OrderStatusUpdateRequest request) =>
        orders.UpdateStatusAsync(id, request.Status);
}
