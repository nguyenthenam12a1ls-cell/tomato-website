using System.Text.Json.Serialization;

namespace Tomato.Application.DTOs.Responses;

public sealed record MerchantUserSummaryDto(
    int Id,
    string Name,
    string Email,
    string Avatar,
    string Phone,
    string Role,
    string Status);

public sealed record MerchantProfileResponseDto(
    MerchantUserSummaryDto? User,
    RestaurantDto Restaurant);

public sealed record MerchantFoodReviewCountDto(int Reviews);

public sealed record MerchantFoodDto(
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
    IReadOnlyList<FoodFlashSaleItemDto> FlashSales,
    FoodFlashSaleItemDto? ActiveFlashSale,
    double EffectivePrice,
    double DiscountPercent,
    [property: JsonPropertyName("_count")]
    MerchantFoodReviewCountDto Count);

public sealed record MerchantInventoryFoodDto(
    int Id,
    string Name,
    int StockQuantity,
    bool IsAvailable,
    DateTime UpdatedAt);

public sealed record PagedItemsResult<T>(
    IReadOnlyList<T> Items,
    PaginationMeta Pagination);

public sealed record MerchantAnalyticsSummaryDto(
    int TotalOrders,
    int ProcessingOrders,
    int DeliveringOrders,
    int DeliveredOrders,
    int CancelledOrders,
    int TotalFoods,
    [property: JsonPropertyName("totalRevenueUSD")]
    double TotalRevenueUsd);

public sealed record MerchantTopDishDto(string FoodName, int TotalQuantity);

public sealed record MerchantAnalyticsDto(
    MerchantAnalyticsSummaryDto Summary,
    IReadOnlyList<MonthlyRevenuePointDto> MonthlyRevenue,
    IReadOnlyList<MerchantTopDishDto> TopDishes);

public sealed record MerchantReviewUserDto(int Id, string Name, string Avatar);

public sealed record MerchantReviewFoodDto(int Id, string Name, string Image);

public sealed record MerchantReviewItemDto(
    int Id,
    int Rating,
    string Comment,
    int UserId,
    int FoodId,
    DateTime CreatedAt,
    MerchantReviewUserDto? User,
    MerchantReviewFoodDto? Food);
