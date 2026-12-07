using System.Text.Json.Serialization;
using Tomato.Application.DTOs.Requests;

namespace Tomato.Application.DTOs.Responses;

public sealed record WishlistFoodDto(
    int Id,
    string Name,
    string Description,
    double Price,
    string Image,
    string Category,
    int? RestaurantId,
    bool IsAvailable,
    int StockQuantity);

public sealed record WishlistItemDto(
    int Id,
    int UserId,
    int FoodId,
    DateTime CreatedAt,
    WishlistFoodDto? Food);

public sealed record WishlistToggleResult(bool Added, string Message);
