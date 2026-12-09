using System.Text.Json.Serialization;

namespace Tomato.Application.DTOs.Responses;

public sealed record FoodRestaurantSummaryDto(
    int Id,
    string Name,
    string Province,
    string District,
    bool IsOpen);

public sealed record FoodDto(
    int Id,
    string Name,
    string Description,
    double Price,
    string Image,
    string Category,
    int? RestaurantId,
    int SpicyLevel,
    bool IsVegetarian,
    int Calories,
    IReadOnlyList<string> DietaryTags,
    IReadOnlyList<string> Allergens,
    int StockQuantity,
    bool IsAvailable,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    FoodRestaurantSummaryDto? Restaurant,
    IReadOnlyList<FoodFlashSaleItemDto> FlashSales,
    FoodFlashSaleItemDto? ActiveFlashSale,
    double EffectivePrice,
    double DiscountPercent,
    double AverageRating = 0,
    int ReviewCount = 0,
    int EstimatedDeliveryMinutes = 30,
    FoodCustomizationConfigDto? CustomizationConfig = null);

public sealed record SearchFoodSuggestionDto(
    int Id,
    string Name,
    string Category,
    string Image,
    double EffectivePrice,
    double DiscountPercent,
    double AverageRating,
    string? RestaurantName);

public sealed record SearchRestaurantSuggestionDto(
    int Id,
    string Name,
    string Province,
    string District,
    string Image,
    double Rating,
    string DeliveryTime);

public sealed record SearchSuggestionsDto(
    string Query,
    IReadOnlyList<SearchFoodSuggestionDto> Dishes,
    IReadOnlyList<SearchRestaurantSuggestionDto> Restaurants,
    IReadOnlyList<string> Ingredients);

public sealed record FoodListResult(
    IReadOnlyList<FoodDto> Items,
    PaginationMeta? Pagination);
