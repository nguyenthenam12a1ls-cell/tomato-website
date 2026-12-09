using Tomato.Domain.Constants;

namespace Tomato.Domain.Entities;

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int? FoodId { get; set; }
    public string FoodName { get; set; } = string.Empty;
    public double BasePrice { get; set; }
    public double FoodPrice { get; set; }
    public int Quantity { get; set; }
    public string OptionsSummary { get; set; } = string.Empty;
    public string OptionsJson { get; set; } = "{}";
    public DateTime CreatedAt { get; set; }

    public Order Order { get; set; } = null!;
    public Food? Food { get; set; }
}
