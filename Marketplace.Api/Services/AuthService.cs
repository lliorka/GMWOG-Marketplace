using Marketplace.Api.Data;
using Marketplace.Api.Middleware;
using Marketplace.Api.Models;
using Marketplace.Shared;
using Marketplace.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Services;

public class AuthService(MarketplaceContext db, PasswordHasher hasher, JwtTokenService jwt)
{
    private const int UserRoleId = 1;

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var login = request.Login.Trim();

        if (request.Password != request.ConfirmPassword)
            throw new AppException("Пароли не совпадают");

        if (await db.Users.AnyAsync(u => u.Login == login))
            throw AppException.Conflict("Пользователь с таким логином уже существует");

        var user = new User
        {
            Login = login,
            PasswordHash = hasher.Hash(request.Password),
            RoleId = UserRoleId,
            CreatedAt = DateTime.Now
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();

        return BuildResponse(user, RoleNames.User);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var login = request.Login.Trim();
        var user = await db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Login == login);

        // Одно сообщение для обоих случаев, чтобы не подсказывать, какие логины существуют.
        if (user == null || !hasher.Verify(request.Password, user.PasswordHash))
            throw new AppException("Неверный логин или пароль", StatusCodes.Status401Unauthorized);

        return BuildResponse(user, user.Role.Name);
    }

    private AuthResponse BuildResponse(User user, string role) => new()
    {
        Token = jwt.CreateToken(user, role),
        UserId = user.UserId,
        Login = user.Login,
        Role = role
    };
}
