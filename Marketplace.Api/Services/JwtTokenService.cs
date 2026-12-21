using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Marketplace.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace Marketplace.Api.Services;

public static class AppClaims
{
    public const string UserId = "userId";
    public const string Login = "login";
    public const string Role = "role";
}

public class JwtTokenService(IConfiguration configuration)
{
    public string CreateToken(User user, string roleName)
    {
        var jwt = configuration.GetSection("Jwt");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));

        var claims = new[]
        {
            new Claim(AppClaims.UserId, user.UserId.ToString()),
            new Claim(AppClaims.Login, user.Login),
            new Claim(AppClaims.Role, roleName)
        };

        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(jwt.GetValue("ExpiresHours", 12)),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirst(AppClaims.UserId)?.Value
                  ?? throw new UnauthorizedAccessException("В токене нет идентификатора пользователя"));
}
