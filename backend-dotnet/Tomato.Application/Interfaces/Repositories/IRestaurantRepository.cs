using Tomato.Application.DTOs.Responses;
using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public interface IRestaurantRepository
{
    Task<IReadOnlyList<RestaurantWithCounts>> FindPublicApprovedOrderedAsync(CancellationToken ct = default);
    Task<IReadOnlyList<RestaurantWithCounts>> FindAllOrderedAsync(string? approvalStatus = null, CancellationToken ct = default);
    Task<IReadOnlyList<Restaurant>> FindWithLocationFilterAsync(string? province, string? district, bool onlyApproved = true, CancellationToken ct = default);
    Task<IReadOnlyList<RestaurantFoodStatRow>> FindFoodsWithStatsByRestaurantIdAsync(int restaurantId, CancellationToken ct = default);
    Task<Restaurant?> FindByIdAsync(int id, CancellationToken ct = default);
    Task<Restaurant?> FindByOwnerIdAsync(int ownerId, CancellationToken ct = default);
    Task<Restaurant> CreateAsync(Restaurant restaurant, CancellationToken ct = default);
    Task<Restaurant> UpdateAsync(Restaurant restaurant, CancellationToken ct = default);
    Task DeleteAsync(Restaurant restaurant, CancellationToken ct = default);
}

public sealed record RestaurantWithCounts(Restaurant Restaurant, int FoodsCount, int OrdersCount);

public sealed record RestaurantFoodStatRow(
    Food Food,
    int SoldCount,
    double AverageRating,
    int ReviewCount);
