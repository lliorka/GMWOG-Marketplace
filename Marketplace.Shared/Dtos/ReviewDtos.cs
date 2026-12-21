using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Marketplace.Shared.Dtos;

public class ReviewDto
{
    public int ReviewId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int UserId { get; set; }
    public string UserLogin { get; set; } = "";
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }

    [JsonIgnore]
    public string Stars => new string('★', Rating) + new string('☆', 5 - Rating);

    /// <summary>Выставляется клиентом: показывать ли кнопку удаления (для админа).</summary>
    [JsonIgnore]
    public bool CanDelete { get; set; }
}

public class ReviewCreateRequest
{
    [Range(1, 5, ErrorMessage = "Оценка должна быть от 1 до 5")]
    public int Rating { get; set; }

    [StringLength(2000, ErrorMessage = "Отзыв слишком длинный (максимум 2000 символов)")]
    public string? Comment { get; set; }
}
