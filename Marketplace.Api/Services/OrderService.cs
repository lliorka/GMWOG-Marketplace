using System.Linq.Expressions;
using Marketplace.Api.Data;
using Marketplace.Api.Middleware;
using Marketplace.Api.Models;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Services;

public class OrderService(MarketplaceContext db)
{
    private static readonly Expression<Func<Order, OrderDto>> ToDto = o => new OrderDto
    {
        OrderId = o.OrderId,
        CreatedAt = o.CreatedAt,
        UserId = o.UserId,
        UserLogin = o.User.Login,
        Status = (OrderStatusType)o.OrderStatusId,
        StatusName = o.OrderStatus.Name,
        DeliveryType = (DeliveryType)o.DeliveryMethodId,
        DeliveryName = o.DeliveryMethod.Name,
        DeliveryAddress = o.DeliveryAddress,
        PickupPointName = o.PickupPoint != null ? o.PickupPoint.Name : null,
        PickupPointAddress = o.PickupPoint != null ? o.PickupPoint.Address : null,
        // Итог считается по цене на момент покупки (OrderItems.UnitPrice).
        Total = o.Items.Sum(i => i.UnitPrice * i.Quantity),
        ItemsCount = o.Items.Sum(i => i.Quantity),
        Items = o.Items
            .OrderBy(i => i.Product.Name)
            .Select(i => new OrderItemDto
            {
                ProductId = i.ProductId,
                ProductName = i.Product.Name,
                ImagePath = i.Product.ImagePath,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            })
            .ToList()
    };

    // ------------------------------------------------------------------
    // Оформление
    // ------------------------------------------------------------------

    public async Task<OrderDto> CheckoutCartAsync(int userId, CheckoutRequest request)
    {
        var cartItems = await db.CartItems.Where(c => c.UserId == userId).ToListAsync();
        if (cartItems.Count == 0)
            throw new AppException("Корзина пуста");

        var lines = cartItems.Select(c => (c.ProductId, c.Quantity)).ToList();
        var orderId = await CreateOrderAsync(userId, lines, request, cartItems);
        return await GetAsync(orderId, userId, isAdmin: false);
    }

    public async Task<OrderDto> BuyNowAsync(int userId, BuyNowRequest request)
    {
        var lines = new List<(int ProductId, int Quantity)> { (request.ProductId, request.Quantity) };
        var orderId = await CreateOrderAsync(userId, lines, request, cartItemsToRemove: null);
        return await GetAsync(orderId, userId, isAdmin: false);
    }

    /// <summary>
    /// Создаёт заказ в одной транзакции: проверяет доступность и остатки, списывает их,
    /// фиксирует цену на момент покупки и (для корзины) очищает корзину.
    /// </summary>
    private async Task<int> CreateOrderAsync(
        int userId,
        List<(int ProductId, int Quantity)> lines,
        CheckoutRequest request,
        List<CartItem>? cartItemsToRemove)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        var ids = lines.Select(l => l.ProductId).ToList();
        var products = await db.Products.Where(p => ids.Contains(p.ProductId)).ToDictionaryAsync(p => p.ProductId);

        var items = new List<OrderItem>();
        decimal total = 0;

        foreach (var (productId, quantity) in lines)
        {
            if (quantity <= 0)
                throw new AppException("Количество должно быть больше нуля");
            if (!products.TryGetValue(productId, out var product))
                throw AppException.NotFound($"Товар #{productId} не найден");
            if (!product.IsAvailable)
                throw new AppException($"Товар «{product.Name}» недоступен для покупки");
            if (product.StockQuantity < quantity)
                throw new AppException(product.StockQuantity == 0
                    ? $"Товара «{product.Name}» нет на складе"
                    : $"Товара «{product.Name}» на складе только {product.StockQuantity} шт.");

            product.StockQuantity -= quantity;
            items.Add(new OrderItem { ProductId = productId, Quantity = quantity, UnitPrice = product.Price });
            total += product.Price * quantity;
        }

        var order = new Order
        {
            UserId = userId,
            CreatedAt = DateTime.Now,
            DeliveryMethodId = (int)request.DeliveryType,
            OrderStatusId = (int)OrderStatusType.Created,
            Items = items
        };

        switch (request.DeliveryType)
        {
            case DeliveryType.Courier:
                if (!MarketplaceRules.IsCourierAllowed(total))
                    throw new AppException(
                        $"Доставка по адресу доступна для заказов дороже {MarketplaceRules.CourierMinTotal:0} ₽. " +
                        "Выберите самовывоз из ПВЗ.");
                if (string.IsNullOrWhiteSpace(request.DeliveryAddress))
                    throw new AppException("Укажите адрес доставки");
                order.DeliveryAddress = request.DeliveryAddress.Trim();
                break;

            case DeliveryType.Pickup:
                if (request.PickupPointId == null)
                    throw new AppException("Выберите пункт выдачи");
                var pointActive = await db.PickupPoints
                    .AnyAsync(p => p.PickupPointId == request.PickupPointId && p.IsActive);
                if (!pointActive)
                    throw new AppException("Выбранный пункт выдачи не найден или закрыт");
                order.PickupPointId = request.PickupPointId;
                break;

            default:
                throw new AppException("Неизвестный способ получения");
        }

        db.Orders.Add(order);
        if (cartItemsToRemove != null)
            db.CartItems.RemoveRange(cartItemsToRemove);

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return order.OrderId;
    }

    // ------------------------------------------------------------------
    // Просмотр
    // ------------------------------------------------------------------

    public async Task<List<OrderDto>> GetUserOrdersAsync(int userId, bool newestFirst)
    {
        var query = db.Orders.AsNoTracking().Where(o => o.UserId == userId);
        query = newestFirst
            ? query.OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.OrderId)
            : query.OrderBy(o => o.CreatedAt).ThenBy(o => o.OrderId);
        return await query.Select(ToDto).ToListAsync();
    }

    public async Task<List<OrderDto>> GetAllOrdersAsync(OrderStatusType? status, bool newestFirst)
    {
        var query = db.Orders.AsNoTracking().AsQueryable();
        if (status.HasValue)
            query = query.Where(o => o.OrderStatusId == (int)status.Value);
        query = newestFirst
            ? query.OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.OrderId)
            : query.OrderBy(o => o.CreatedAt).ThenBy(o => o.OrderId);
        return await query.Select(ToDto).ToListAsync();
    }

    /// <summary>Пользователь видит только свои заказы, администратор — любые.</summary>
    public async Task<OrderDto> GetAsync(int orderId, int userId, bool isAdmin) =>
        await db.Orders.AsNoTracking()
            .Where(o => o.OrderId == orderId && (isAdmin || o.UserId == userId))
            .Select(ToDto)
            .FirstOrDefaultAsync()
        ?? throw AppException.NotFound("Заказ не найден");

    // ------------------------------------------------------------------
    // Администрирование
    // ------------------------------------------------------------------

    public async Task<OrderDto> UpdateStatusAsync(int orderId, OrderStatusType newStatus)
    {
        if (!Enum.IsDefined(newStatus))
            throw new AppException("Неизвестный статус");

        var order = await db.Orders.Include(o => o.Items).ThenInclude(i => i.Product)
                        .FirstOrDefaultAsync(o => o.OrderId == orderId)
                    ?? throw AppException.NotFound("Заказ не найден");

        var current = (OrderStatusType)order.OrderStatusId;
        if (current == newStatus)
            return await GetAsync(orderId, 0, isAdmin: true);
        if (current is OrderStatusType.Cancelled or OrderStatusType.Received)
            throw new AppException($"Заказ в статусе «{MarketplaceRules.StatusNames[current]}» уже нельзя изменить");

        // При отмене возвращаем товары на склад.
        if (newStatus == OrderStatusType.Cancelled)
        {
            foreach (var item in order.Items)
                item.Product.StockQuantity += item.Quantity;
        }

        order.OrderStatusId = (int)newStatus;
        await db.SaveChangesAsync();
        return await GetAsync(orderId, 0, isAdmin: true);
    }
}
