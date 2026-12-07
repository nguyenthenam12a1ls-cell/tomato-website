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

        return await query.OrderByDescending(r => r.CreatedAt).ToListAsync(ct);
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
