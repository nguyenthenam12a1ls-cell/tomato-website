using System.Text.Json.Serialization;

namespace Tomato.Application.DTOs.Responses;

public sealed record RestaurantCountDto(
    int Foods,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Orders = null);

public sealed record RestaurantDto(
    int Id,
    string Name,
    string Description,
    string Address,
    string Province,
    string District,
    double? Latitude,
    double? Longitude,
    string Image,
    string Logo,
    double Rating,
    string DeliveryTime,
    string DeliveryFee,
    string Hours,
    string CategoryMapping,
    IReadOnlyList<string> Tags,
    bool IsOpen,
    double CommissionRate,
    string ApprovalStatus,
    DateTime? ApprovedAt,
    string RejectionReason,
    string BusinessLicense,
    int? OwnerId,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    [property: JsonPropertyName("_count"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    RestaurantCountDto? Count = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    double? DistanceKm = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    bool? IsNearby = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? EstimatedDeliveryTime = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? EstimatedDeliveryFee = null);

public sealed record UserLocationPointDto(double Lat, double Lng);

public sealed record NearbyRestaurantsResponseDto(
    IReadOnlyList<RestaurantDto> Restaurants,
    IReadOnlyList<RestaurantDto> AllRestaurants,
    int NearbyCount,
    int TotalCount,
    bool FallbackToAll,
    double? AppliedRadiusKm,
    UserLocationPointDto? UserLocation);

public sealed record RestaurantCollectionDto(
    string Key,
    string Title,
    string Subtitle,
    string Icon,
    int RestaurantCount);

public sealed record PopularDishDto(
    FoodDto Food,
    int SoldCount,
    double AverageRating,
    int ReviewCount,
    string HighlightTag);

public sealed record RestaurantHighlightsDto(
    int RestaurantId,
    IReadOnlyList<PopularDishDto> BestSellers,
    IReadOnlyList<PopularDishDto> TopRated,
    IReadOnlyList<PopularDishDto> Featured);
