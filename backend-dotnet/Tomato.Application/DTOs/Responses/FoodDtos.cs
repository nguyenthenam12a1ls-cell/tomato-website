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
    double DiscountPercent);

public sealed record FoodListResult(
    IReadOnlyList<FoodDto> Items,
    PaginationMeta? Pagination);
