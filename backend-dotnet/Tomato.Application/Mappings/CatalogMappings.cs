using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Entities;

namespace Tomato.Application.Mappings;

public static class Phase1Mappings
{
    public static UserProfileDto ToProfileDto(this User user) => new(
        user.Id,
        user.Name,
        user.Email,
        user.Role,
        user.Status,
        user.Avatar,
        user.Phone,
        user.Street,
        user.Ward,
        user.Province,
        user.Country,
        user.Dob,
        user.Gender,
        user.Bio);

    public static CategoryDto ToDto(this Category category) => new(
        category.Id,
        category.Name,
        category.Slug,
        category.Description,
        category.Image,
        category.IsActive,
        category.OrderIndex,
        category.CreatedAt,
        category.UpdatedAt);

    public static FoodDto ToFoodDto(this Food food, DateTime? utcNow = null)
    {
        var now = utcNow ?? DateTime.UtcNow;
        var activeFlashSales = food.FlashSales
            .Where(fs => fs.IsActive && fs.EndsAt > now)
            .Select(fs => new FoodFlashSaleItemDto(
                fs.Id,
                fs.FoodId,
                fs.DiscountPercent,
                fs.SalePrice,
                fs.EndsAt,
                fs.IsActive,
                fs.CreatedAt))
            .ToList();

        var activeFlashSale = activeFlashSales.FirstOrDefault();
        var effectivePrice = activeFlashSale?.SalePrice ?? food.Price;
        var discountPercent = activeFlashSale?.DiscountPercent ?? 0;

        var restaurantSummary = food.Restaurant is null
            ? null
            : new FoodRestaurantSummaryDto(
                food.Restaurant.Id,
                food.Restaurant.Name,
                food.Restaurant.Province,
                food.Restaurant.District,
                food.Restaurant.IsOpen);

        return new FoodDto(
            food.Id,
            food.Name,
            food.Description,
            food.Price,
            food.Image,
            food.Category,
            food.RestaurantId,
            food.SpicyLevel,
            food.IsVegetarian,
            food.Calories,
            JsonArrayHelper.ParseStringList(food.DietaryTags),
            JsonArrayHelper.ParseStringList(food.Allergens),
            food.StockQuantity,
            food.IsAvailable,
            food.CreatedAt,
            food.UpdatedAt,
            restaurantSummary,
            activeFlashSales,
            activeFlashSale,
            effectivePrice,
            discountPercent);
    }

    public static RestaurantDto ToDto(
        this Restaurant restaurant,
        RestaurantCountDto? count = null,
        double? distanceKm = null,
        bool? isNearby = null,
        string? estimatedDeliveryTime = null,
        string? estimatedDeliveryFee = null) => new(
            restaurant.Id,
            restaurant.Name,
            restaurant.Description,
            restaurant.Address,
            restaurant.Province,
            restaurant.District,
            restaurant.Latitude,
            restaurant.Longitude,
            restaurant.Image,
            restaurant.Logo,
            restaurant.Rating,
            restaurant.DeliveryTime,
            restaurant.DeliveryFee,
            restaurant.Hours,
            restaurant.CategoryMapping,
            JsonArrayHelper.ParseStringList(restaurant.Tags),
            restaurant.IsOpen,
            restaurant.CommissionRate,
            restaurant.ApprovalStatus,
            restaurant.ApprovedAt,
            restaurant.RejectionReason,
            restaurant.BusinessLicense,
            restaurant.OwnerId,
            restaurant.CreatedAt,
            restaurant.UpdatedAt,
            count,
            distanceKm,
            isNearby,
            estimatedDeliveryTime,
            estimatedDeliveryFee);

    public static RestaurantDto ToPublicDto(this RestaurantWithCounts item) =>
        item.Restaurant.ToDto(new RestaurantCountDto(item.FoodsCount));

    public static FlashSaleDto ToDto(this FlashSale fs) => new(
        fs.Id,
        fs.FoodId,
        fs.DiscountPercent,
        fs.SalePrice,
        fs.EndsAt,
        fs.IsActive,
        fs.CreatedAt,
        fs.Food is null
            ? null
            : new FlashSaleFoodDetailDto(
                fs.Food.Id,
                fs.Food.Name,
                fs.Food.Description,
                fs.Food.Price,
                fs.Food.Image,
                fs.Food.Category,
                fs.Food.RestaurantId,
                fs.Food.SpicyLevel,
                fs.Food.IsVegetarian,
                fs.Food.Calories,
                fs.Food.DietaryTags,
                fs.Food.Allergens,
                fs.Food.StockQuantity,
                fs.Food.IsAvailable,
                fs.Food.CreatedAt,
                fs.Food.UpdatedAt));
}
