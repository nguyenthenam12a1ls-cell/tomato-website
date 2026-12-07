namespace Tomato.Application.DTOs.Requests;

public sealed class CreateFlashSaleRequest
{
    public int FoodId { get; set; }
    public double DiscountPercent { get; set; }
    public double SalePrice { get; set; }
    public DateTime EndsAt { get; set; }
}
