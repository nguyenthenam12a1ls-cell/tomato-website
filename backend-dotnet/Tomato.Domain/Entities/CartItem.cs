using Tomato.Domain.Constants;

namespace Tomato.Domain.Entities;

public class CartItem
{
    public int Id { get; set; }
    public int CartId { get; set; }
    public int FoodId { get; set; }
    public string OptionHash { get; set; } = "default";
    public string OptionsJson { get; set; } = "{}";
    public int Quantity { get; set; } = 1;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Cart Cart { get; set; } = null!;
    public Food Food { get; set; } = null!;
}
