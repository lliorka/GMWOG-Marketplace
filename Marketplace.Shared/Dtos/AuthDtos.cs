using System.ComponentModel.DataAnnotations;

namespace Marketplace.Shared.Dtos;

public class RegisterRequest
{
    [Required(ErrorMessage = "Введите логин")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Логин должен быть от 3 до 50 символов")]
    public string Login { get; set; } = "";

    [Required(ErrorMessage = "Введите пароль")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Пароль должен быть не короче 6 символов")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Повторите пароль")]
    public string ConfirmPassword { get; set; } = "";
}

public class LoginRequest
{
    [Required(ErrorMessage = "Введите логин")]
    public string Login { get; set; } = "";

    [Required(ErrorMessage = "Введите пароль")]
    public string Password { get; set; } = "";
}

public class AuthResponse
{
    public string Token { get; set; } = "";
    public int UserId { get; set; }
    public string Login { get; set; } = "";
    public string Role { get; set; } = "";
}

public class ErrorResponse
{
    public string Message { get; set; } = "";
}
