using System.Text.Json.Serialization;

namespace Tomato.Application.DTOs.Responses;

public sealed record FoodFlashSaleItemDto(
    int Id,
    int FoodId,
    double DiscountPercent,
    double SalePrice,
    DateTime EndsAt,
    bool IsActive,
    DateTime CreatedAt);

public sealed record FlashSaleFoodDetailDto(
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
    string DietaryTags,
    string Allergens,
    int StockQuantity,
    bool IsAvailable,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record FlashSaleDto(
    int Id,
    int FoodId,
    double DiscountPercent,
    double SalePrice,
    DateTime EndsAt,
    bool IsActive,
    DateTime CreatedAt,
    FlashSaleFoodDetailDto? Food);

public sealed record FlashSaleRotationResult(
    IReadOnlyList<FlashSaleDto> FlashSales,
    bool Rotated,
    DateTime? EndsAt = null);
