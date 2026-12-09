using Tomato.Domain.Constants;

namespace Tomato.Domain.Entities;

public class Food
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public double Price { get; set; }
    public string Image { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int? RestaurantId { get; set; }
    public int SpicyLevel { get; set; }
    public bool IsVegetarian { get; set; }
    public int Calories { get; set; }
    public string DietaryTags { get; set; } = "[]";
    public string Allergens { get; set; } = "[]";
    public string CustomizationConfigJson { get; set; } = string.Empty;
    public int StockQuantity { get; set; } = 100;
    public bool IsAvailable { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Restaurant? Restaurant { get; set; }
    public ICollection<CartItem> CartItems { get; set; } = [];
    public ICollection<OrderItem> OrderItems { get; set; } = [];
    public ICollection<Review> Reviews { get; set; } = [];
    public ICollection<Wishlist> Wishlists { get; set; } = [];
    public ICollection<FlashSale> FlashSales { get; set; } = [];
}
