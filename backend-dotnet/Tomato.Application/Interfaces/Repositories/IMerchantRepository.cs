using Tomato.Application.DTOs.Responses;
using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public interface IMerchantRepository
{
    Task<User?> FindUserSummaryAsync(int userId, CancellationToken ct = default);
    Task<Restaurant?> FindRestaurantByIdAsync(int restaurantId, CancellationToken ct = default);
    Task<Restaurant> UpdateRestaurantAsync(Restaurant restaurant, CancellationToken ct = default);
    Task<IReadOnlyList<MerchantFoodWithReviewCount>> FindFoodsByRestaurantAsync(int restaurantId, CancellationToken ct = default);
    Task<Food?> FindFoodByIdAsync(int foodId, CancellationToken ct = default);
    Task<Food> UpdateFoodInventoryAsync(int foodId, int? stockQuantity, bool? isAvailable, CancellationToken ct = default);
    Task<(IReadOnlyList<Order> Items, int Total)> FindOrdersByRestaurantAsync(
        int restaurantId,
        string? status,
        string? search,
        int page,
        int limit,
        CancellationToken ct = default);
    Task<Order?> FindOrderByIdAsync(int orderId, CancellationToken ct = default);
    Task<Order?> UpdateOrderStatusTxAsync(
        int orderId,
        string newStatus,
        bool restoreStock,
        CancellationToken ct = default);
    Task<MerchantAnalyticsDto> GetRestaurantAnalyticsAsync(int restaurantId, int year, CancellationToken ct = default);
    Task<(IReadOnlyList<Review> Items, int Total)> FindReviewsByRestaurantAsync(
        int restaurantId,
        int page,
        int limit,
        CancellationToken ct = default);
}

public sealed record MerchantFoodWithReviewCount(Food Food, int ReviewsCount);
