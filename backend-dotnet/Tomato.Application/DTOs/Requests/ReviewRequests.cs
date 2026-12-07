namespace Tomato.Application.DTOs.Requests;

public sealed class AddReviewRequest
{
    public int FoodId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
}
