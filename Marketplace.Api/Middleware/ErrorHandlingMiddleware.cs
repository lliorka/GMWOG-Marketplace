using Marketplace.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Middleware;

/// <summary>Ошибка бизнес-логики, которую нужно показать пользователю.</summary>
public class AppException(string message, int statusCode = StatusCodes.Status400BadRequest) : Exception(message)
{
    public int StatusCode { get; } = statusCode;

    public static AppException NotFound(string message) => new(message, StatusCodes.Status404NotFound);
    public static AppException Conflict(string message) => new(message, StatusCodes.Status409Conflict);
    public static AppException Forbidden(string message) => new(message, StatusCodes.Status403Forbidden);
}

/// <summary>Перехватывает исключения и возвращает клиенту JSON вида { "message": "..." }.</summary>
public class ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (AppException ex)
        {
            await WriteAsync(context, ex.StatusCode, ex.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            await WriteAsync(context, StatusCodes.Status409Conflict,
                "Данные изменились, пока вы оформляли действие (например, остаток товара). Обновите страницу и попробуйте снова.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Необработанная ошибка");
            await WriteAsync(context, StatusCodes.Status500InternalServerError, "Внутренняя ошибка сервера");
        }
    }

    private static async Task WriteAsync(HttpContext context, int statusCode, string message)
    {
        if (context.Response.HasStarted) return;
        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(new ErrorResponse { Message = message });
    }
}
