using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using System.Net.Http;

namespace Marketplace.Wpf.Services;

public class ApiException(string message, int statusCode = 0) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

/// <summary>
/// Единая точка обращения WPF-клиента к API. Каждый метод = один эндпоинт.
/// </summary>
public static class ApiClient
{
    /// <summary>Адрес API (см. Marketplace.Api/Properties/launchSettings.json).</summary>
    public const string BaseUrl = "http://localhost:5000/";

    private static readonly HttpClient Http = new() { BaseAddress = new Uri(BaseUrl), Timeout = TimeSpan.FromSeconds(30) };

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // ------------------------------------------------------------------
    // Авторизация
    // ------------------------------------------------------------------

    public static Task<AuthResponse> RegisterAsync(RegisterRequest r) => PostAsync<AuthResponse>("api/auth/register", r);
    public static Task<AuthResponse> LoginAsync(LoginRequest r) => PostAsync<AuthResponse>("api/auth/login", r);

    // ------------------------------------------------------------------
    // Каталог
    // ------------------------------------------------------------------

    public static Task<List<ProductDto>> GetProductsAsync(ProductQuery q)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(q.Search)) parts.Add("search=" + Uri.EscapeDataString(q.Search.Trim()));
        if (q.CategoryId is > 0) parts.Add("categoryId=" + q.CategoryId);
        if (q.MinPrice.HasValue) parts.Add("minPrice=" + q.MinPrice.Value.ToString(CultureInfo.InvariantCulture));
        if (q.MaxPrice.HasValue) parts.Add("maxPrice=" + q.MaxPrice.Value.ToString(CultureInfo.InvariantCulture));
        if (q.OnlyAvailable) parts.Add("onlyAvailable=true");
        if (!string.IsNullOrWhiteSpace(q.Sort)) parts.Add("sort=" + q.Sort);
        var url = "api/products" + (parts.Count > 0 ? "?" + string.Join("&", parts) : "");
        return GetAsync<List<ProductDto>>(url);
    }

    public static Task<ProductDto> GetProductAsync(int id) => GetAsync<ProductDto>($"api/products/{id}");
    public static Task<ProductDto> CreateProductAsync(ProductEditRequest r) => PostAsync<ProductDto>("api/products", r);
    public static Task<ProductDto> UpdateProductAsync(int id, ProductEditRequest r) => PutAsync<ProductDto>($"api/products/{id}", r);
    public static Task SetStockAsync(int id, int stock) =>
        SendAsync(HttpMethod.Patch, $"api/products/{id}/stock", new StockUpdateRequest { StockQuantity = stock });
    public static Task SetAvailabilityAsync(int id, bool isAvailable) =>
        SendAsync(HttpMethod.Patch, $"api/products/{id}/availability", new AvailabilityUpdateRequest { IsAvailable = isAvailable });

    public static Task<List<CategoryDto>> GetCategoriesAsync() => GetAsync<List<CategoryDto>>("api/categories");
    public static Task<CategoryDto> CreateCategoryAsync(string name) =>
        PostAsync<CategoryDto>("api/categories", new CategoryEditRequest { Name = name });
    public static Task<CategoryDto> UpdateCategoryAsync(int id, string name) =>
        PutAsync<CategoryDto>($"api/categories/{id}", new CategoryEditRequest { Name = name });

    // ------------------------------------------------------------------
    // Отзывы
    // ------------------------------------------------------------------

    public static Task<List<ReviewDto>> GetReviewsAsync(int productId) => GetAsync<List<ReviewDto>>($"api/products/{productId}/reviews");
    public static Task<ReviewDto> AddReviewAsync(int productId, ReviewCreateRequest r) =>
        PostAsync<ReviewDto>($"api/products/{productId}/reviews", r);
    public static Task<List<ReviewDto>> GetLatestReviewsAsync() => GetAsync<List<ReviewDto>>("api/reviews");
    public static Task DeleteReviewAsync(int reviewId) => SendAsync(HttpMethod.Delete, $"api/reviews/{reviewId}");

    // ------------------------------------------------------------------
    // Корзина и избранное
    // ------------------------------------------------------------------

    public static Task<CartDto> GetCartAsync() => GetAsync<CartDto>("api/cart");
    public static Task AddToCartAsync(int productId, int quantity = 1) =>
        SendAsync(HttpMethod.Post, "api/cart", new AddToCartRequest { ProductId = productId, Quantity = quantity });
    public static Task UpdateCartQuantityAsync(int productId, int quantity) =>
        SendAsync(HttpMethod.Put, $"api/cart/{productId}", new QuantityUpdateRequest { Quantity = quantity });
    public static Task RemoveFromCartAsync(int productId) => SendAsync(HttpMethod.Delete, $"api/cart/{productId}");

    public static Task<List<ProductDto>> GetFavoritesAsync() => GetAsync<List<ProductDto>>("api/favorites");
    public static Task AddToFavoritesAsync(int productId) => SendAsync(HttpMethod.Post, $"api/favorites/{productId}");
    public static Task RemoveFromFavoritesAsync(int productId) => SendAsync(HttpMethod.Delete, $"api/favorites/{productId}");
    public static Task MoveFavoriteToCartAsync(int productId) => SendAsync(HttpMethod.Post, $"api/favorites/{productId}/to-cart");

    // ------------------------------------------------------------------
    // ПВЗ
    // ------------------------------------------------------------------

    public static Task<List<PickupPointDto>> GetPickupPointsAsync(bool includeInactive = false) =>
        GetAsync<List<PickupPointDto>>("api/pickup-points" + (includeInactive ? "?includeInactive=true" : ""));
    public static Task<PickupPointDto> CreatePickupPointAsync(PickupPointEditRequest r) => PostAsync<PickupPointDto>("api/pickup-points", r);
    public static Task<PickupPointDto> UpdatePickupPointAsync(int id, PickupPointEditRequest r) =>
        PutAsync<PickupPointDto>($"api/pickup-points/{id}", r);

    // ------------------------------------------------------------------
    // Заказы
    // ------------------------------------------------------------------

    public static Task<OrderDto> CheckoutAsync(CheckoutRequest r) => PostAsync<OrderDto>("api/orders/checkout", r);
    public static Task<OrderDto> BuyNowAsync(BuyNowRequest r) => PostAsync<OrderDto>("api/orders/buy-now", r);
    public static Task<List<OrderDto>> GetMyOrdersAsync(bool newestFirst) =>
        GetAsync<List<OrderDto>>("api/orders?sort=" + (newestFirst ? "desc" : "asc"));
    public static Task<OrderDto> GetOrderAsync(int id) => GetAsync<OrderDto>($"api/orders/{id}");

    public static Task<List<OrderDto>> GetAllOrdersAsync(OrderStatusType? status, bool newestFirst)
    {
        var url = "api/admin/orders?sort=" + (newestFirst ? "desc" : "asc");
        if (status.HasValue) url += "&status=" + status.Value;
        return GetAsync<List<OrderDto>>(url);
    }

    public static Task<OrderDto> UpdateOrderStatusAsync(int orderId, OrderStatusType status) =>
        SendAsync<OrderDto>(HttpMethod.Patch, $"api/admin/orders/{orderId}/status", new OrderStatusUpdateRequest { Status = status });

    // ------------------------------------------------------------------
    // Низкоуровневые методы
    // ------------------------------------------------------------------

    private static Task<T> GetAsync<T>(string url) => SendAsync<T>(HttpMethod.Get, url);
    private static Task<T> PostAsync<T>(string url, object body) => SendAsync<T>(HttpMethod.Post, url, body);
    private static Task<T> PutAsync<T>(string url, object body) => SendAsync<T>(HttpMethod.Put, url, body);

    private static async Task SendAsync(HttpMethod method, string url, object? body = null)
    {
        using var response = await SendRawAsync(method, url, body);
    }

    private static async Task<T> SendAsync<T>(HttpMethod method, string url, object? body = null)
    {
        using var response = await SendRawAsync(method, url, body);
        var result = await response.Content.ReadFromJsonAsync<T>(JsonOptions);
        return result ?? throw new ApiException("Сервер вернул пустой ответ");
    }

    private static async Task<HttpResponseMessage> SendRawAsync(HttpMethod method, string url, object? body)
    {
        using var request = new HttpRequestMessage(method, url);
        if (Session.Token != null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Session.Token);
        if (body != null)
            request.Content = JsonContent.Create(body, body.GetType(), options: JsonOptions);

        HttpResponseMessage response;
        try
        {
            response = await Http.SendAsync(request);
        }
        catch (HttpRequestException)
        {
            throw new ApiException($"Не удалось подключиться к API ({BaseUrl}). Проверьте, что сервер запущен.");
        }
        catch (TaskCanceledException)
        {
            throw new ApiException("Сервер не ответил вовремя.");
        }

        if (response.IsSuccessStatusCode)
            return response;

        var message = await ReadErrorAsync(response);
        var code = (int)response.StatusCode;
        response.Dispose();
        throw new ApiException(message, code);
    }

    /// <summary>Достаёт понятное сообщение из ответа: { message } или ошибки валидации { errors }.</summary>
    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        try
        {
            var text = await response.Content.ReadAsStringAsync();
            if (!string.IsNullOrWhiteSpace(text))
            {
                using var doc = JsonDocument.Parse(text);
                var root = doc.RootElement;

                if (root.TryGetProperty("message", out var msg) && msg.ValueKind == JsonValueKind.String)
                    return msg.GetString()!;

                if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                {
                    var lines = errors.EnumerateObject()
                        .SelectMany(p => p.Value.EnumerateArray().Select(v => v.GetString()))
                        .Where(s => !string.IsNullOrWhiteSpace(s));
                    return string.Join(Environment.NewLine, lines);
                }

                if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                    return title.GetString()!;
            }
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            // Тело не JSON — вернём общее сообщение ниже.
        }

        return response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Войдите в аккаунт, чтобы выполнить это действие.",
            HttpStatusCode.Forbidden => "Недостаточно прав для этого действия.",
            HttpStatusCode.NotFound => "Не найдено.",
            _ => $"Ошибка сервера ({(int)response.StatusCode})."
        };
    }
}
