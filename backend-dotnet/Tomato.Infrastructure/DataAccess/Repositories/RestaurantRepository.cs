using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed class RestaurantRepository : IRestaurantRepository
{
    private readonly TomatoDbContext _db;

    public RestaurantRepository(TomatoDbContext db) => _db = db;

    public async Task<IReadOnlyList<RestaurantWithCounts>> FindPublicApprovedOrderedAsync(CancellationToken ct = default)
    {
        var rows = await _db.Restaurants
            .AsNoTracking()
            .Where(r => r.ApprovalStatus == ApprovalStatuses.Approved)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                Restaurant = r,
                FoodsCount = r.Foods.Count,
                OrdersCount = r.Orders.Count
            })
            .ToListAsync(ct);

        return rows.Select(x => new RestaurantWithCounts(x.Restaurant, x.FoodsCount, x.OrdersCount)).ToList();
    }

    public async Task<IReadOnlyList<RestaurantWithCounts>> FindAllOrderedAsync(string? approvalStatus = null, CancellationToken ct = default)
    {
        var query = _db.Restaurants.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(approvalStatus))
        {
            query = query.Where(r => r.ApprovalStatus == approvalStatus);
        }

        var rows = await query
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                Restaurant = r,
                FoodsCount = r.Foods.Count,
                OrdersCount = r.Orders.Count
            })
            .ToListAsync(ct);

        return rows.Select(x => new RestaurantWithCounts(x.Restaurant, x.FoodsCount, x.OrdersCount)).ToList();
    }

    public async Task<IReadOnlyList<Restaurant>> FindWithLocationFilterAsync(
        string? province,
        string? district,
        bool onlyApproved = true,
        CancellationToken ct = default)
    {
        var query = _db.Restaurants.AsNoTracking();
        if (onlyApproved)
        {
            query = query.Where(r => r.ApprovalStatus == ApprovalStatuses.Approved);
        }

        if (!string.IsNullOrWhiteSpace(province))
        {
            var p = province.Trim().ToLower();
            query = query.Where(r => r.Province.ToLower().Contains(p));
        }

        if (!string.IsNullOrWhiteSpace(district))
        {
            var d = district.Trim().ToLower();
            query = query.Where(r => r.District.ToLower().Contains(d));
        }

        return await query
            .Include(r => r.Foods)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<RestaurantFoodStatRow>> FindFoodsWithStatsByRestaurantIdAsync(
        int restaurantId,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var foods = await _db.Foods
            .AsNoTracking()
            .Where(f => f.RestaurantId == restaurantId)
            .Include(f => f.Restaurant)
            .Include(f => f.FlashSales.Where(fs => fs.IsActive && fs.EndsAt > now))
            .OrderBy(f => f.Id)
            .ToListAsync(ct);

        if (foods.Count == 0)
        {
            return [];
        }

        var foodIds = foods.Select(f => f.Id).ToList();

        var soldByFood = await _db.OrderItems
            .AsNoTracking()
            .Where(oi => oi.FoodId.HasValue &&
                         foodIds.Contains(oi.FoodId.Value) &&
                         oi.Order.Status != OrderStatuses.Cancelled &&
                         (oi.Order.Payment || oi.Order.Status == OrderStatuses.Delivered))
            .GroupBy(oi => oi.FoodId!.Value)
            .Select(g => new { FoodId = g.Key, SoldCount = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.FoodId, x => x.SoldCount, ct);

        var reviewsByFood = await _db.Reviews
            .AsNoTracking()
            .Where(r => foodIds.Contains(r.FoodId))
            .GroupBy(r => r.FoodId)
            .Select(g => new
            {
                FoodId = g.Key,
                ReviewCount = g.Count(),
                AverageRating = g.Average(x => (double)x.Rating)
            })
            .ToDictionaryAsync(x => x.FoodId, ct);

        return foods.Select(food =>
        {
            var sold = soldByFood.GetValueOrDefault(food.Id, 0);
            var rev = reviewsByFood.GetValueOrDefault(food.Id);
            var avg = rev is not null ? Math.Round(rev.AverageRating, 1, MidpointRounding.AwayFromZero) : 0.0;
            return new RestaurantFoodStatRow(food, sold, avg, rev?.ReviewCount ?? 0);
        }).ToList();
    }

    public async Task<Restaurant?> FindByIdAsync(int id, CancellationToken ct = default) =>
        await _db.Restaurants.FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<Restaurant?> FindByOwnerIdAsync(int ownerId, CancellationToken ct = default) =>
        await _db.Restaurants.AsNoTracking().FirstOrDefaultAsync(r => r.OwnerId == ownerId, ct);

    public async Task<Restaurant> CreateAsync(Restaurant restaurant, CancellationToken ct = default)
    {
        await _db.Restaurants.AddAsync(restaurant, ct);
        await _db.SaveChangesAsync(ct);
        return restaurant;
    }

    public async Task<Restaurant> UpdateAsync(Restaurant restaurant, CancellationToken ct = default)
    {
        _db.Restaurants.Update(restaurant);
        await _db.SaveChangesAsync(ct);
        return restaurant;
    }

    public async Task DeleteAsync(Restaurant restaurant, CancellationToken ct = default)
    {
        _db.Restaurants.Remove(restaurant);
        await _db.SaveChangesAsync(ct);
    }
}
