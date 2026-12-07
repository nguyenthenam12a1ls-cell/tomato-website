namespace Tomato.Domain.Entities;

public class FlashSale
{
    public int Id { get; set; }
    public int FoodId { get; set; }
    public double DiscountPercent { get; set; }
    public double SalePrice { get; set; }
    public DateTime EndsAt { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public Food Food { get; set; } = null!;
}
