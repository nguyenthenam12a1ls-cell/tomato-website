namespace Tomato.Application.DTOs.Requests;

public sealed class FoodQueryRequest
{
    public string? Category { get; set; }
    public string? Search { get; set; }
    public int? Page { get; set; }
    public int? Limit { get; set; }
    public double? MinRating { get; set; }
    public double? MinPrice { get; set; }
    public double? MaxPrice { get; set; }
    public int? MaxDeliveryMinutes { get; set; }
    public bool? OnlyDeals { get; set; }
    public bool? IsVegetarian { get; set; }
    public int? MaxSpicyLevel { get; set; }
    public string? DietaryTag { get; set; }
    public string? SortBy { get; set; }
}

public sealed class AddFoodRequest
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public double Price { get; set; }
    public string Category { get; set; } = string.Empty;
    public int? RestaurantId { get; set; }
    public int? SpicyLevel { get; set; }
    public bool? IsVegetarian { get; set; }
    public int? Calories { get; set; }
    public int? StockQuantity { get; set; }
    public bool? IsAvailable { get; set; }
    public string? DietaryTags { get; set; }
    public string? Allergens { get; set; }
}

public sealed class UpdateFoodRequest
{
    public int? Id { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public double? Price { get; set; }
    public string? Category { get; set; }
    public string? RestaurantId { get; set; }
    public int? SpicyLevel { get; set; }
    public bool? IsVegetarian { get; set; }
    public int? Calories { get; set; }
    public int? StockQuantity { get; set; }
    public bool? IsAvailable { get; set; }
    public string? DietaryTags { get; set; }
    public string? Allergens { get; set; }
}

public sealed class RemoveFoodRequest
{
    public int Id { get; set; }
}
