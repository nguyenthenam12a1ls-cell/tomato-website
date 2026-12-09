using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed partial class MerchantRepository : IMerchantRepository
{
    private readonly TomatoDbContext _db;

    public MerchantRepository(TomatoDbContext db)
    {
        _db = db;
    }

    public async Task<User?> FindUserSummaryAsync(int userId, CancellationToken ct = default)
    {
        return await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);
    }

    public async Task<Restaurant?> FindRestaurantByIdAsync(int restaurantId, CancellationToken ct = default)
    {
        return await _db.Restaurants.FirstOrDefaultAsync(r => r.Id == restaurantId, ct);
    }

    public async Task<Restaurant> UpdateRestaurantAsync(Restaurant restaurant, CancellationToken ct = default)
    {
        _db.Restaurants.Update(restaurant);
        await _db.SaveChangesAsync(ct);
        return restaurant;
    }

    public async Task<IReadOnlyList<MerchantFoodWithReviewCount>> FindFoodsByRestaurantAsync(int restaurantId, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var rows = await _db.Foods
            .AsNoTracking()
            .Where(f => f.RestaurantId == restaurantId)
            .Include(f => f.FlashSales.Where(fs => fs.IsActive && fs.EndsAt > now).OrderByDescending(fs => fs.CreatedAt))
            .OrderByDescending(f => f.CreatedAt)
            .Select(f => new { Food = f, ReviewsCount = f.Reviews.Count })
            .ToListAsync(ct);

        return rows.Select(x => new MerchantFoodWithReviewCount(x.Food, x.ReviewsCount)).ToList();
    }

    public async Task<Food?> FindFoodByIdAsync(int foodId, CancellationToken ct = default)
    {
        return await _db.Foods.AsNoTracking().FirstOrDefaultAsync(f => f.Id == foodId, ct);
    }

    public async Task<Food> UpdateFoodInventoryAsync(int foodId, int? stockQuantity, bool? isAvailable, CancellationToken ct = default)
    {
        var food = await _db.Foods.FirstAsync(f => f.Id == foodId, ct);
        if (stockQuantity.HasValue)
        {
            food.StockQuantity = stockQuantity.Value;
        }
        if (isAvailable.HasValue)
        {
            food.IsAvailable = isAvailable.Value;
        }
        food.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return food;
    }

    public async Task<(IReadOnlyList<Order> Items, int Total)> FindOrdersByRestaurantAsync(int restaurantId, string? status, string? search, int page, int limit, CancellationToken ct = default)
    {
        var query = _db.Orders.AsNoTracking().Where(o => o.RestaurantId == restaurantId);

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(o => o.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim();
            var qLower = q.ToLower();
            var stripped = OrdPrefixRegex().Replace(q, string.Empty);
            var hasNumeric = int.TryParse(stripped, out var numericId) && numericId > 0;

            query = query.Where(o =>
                o.FirstName.ToLower().Contains(qLower) ||
                o.LastName.ToLower().Contains(qLower) ||
                o.Phone.ToLower().Contains(qLower) ||
                (hasNumeric && o.Id == numericId));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .Include(o => o.Items)
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * limit)
            .Take(limit)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<Order?> FindOrderByIdAsync(int orderId, CancellationToken ct = default)
    {
        return await _db.Orders.AsNoTracking().Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == orderId, ct);
    }

    public async Task<Order?> UpdateOrderStatusTxAsync(int orderId, string newStatus, bool restoreStock, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var now = DateTime.UtcNow;

        var rows = newStatus == OrderStatuses.Cancelled
            ? await _db.Orders
                .Where(o => o.Id == orderId && o.Status != OrderStatuses.Delivered && o.Status != OrderStatuses.Cancelled)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(o => o.Status, newStatus)
                    .SetProperty(o => o.CancelledAt, now)
                    .SetProperty(o => o.CancelReason, "Merchant cancelled")
                    .SetProperty(o => o.UpdatedAt, now), ct)
            : await _db.Orders
                .Where(o => o.Id == orderId && o.Status != OrderStatuses.Delivered && o.Status != OrderStatuses.Cancelled)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(o => o.Status, newStatus)
                    .SetProperty(o => o.UpdatedAt, now), ct);

        if (rows == 0)
        {
            await tx.RollbackAsync(ct);
            return null;
        }

        if (restoreStock)
        {
            var items = await _db.OrderItems
                .AsNoTracking()
                .Where(i => i.OrderId == orderId && i.FoodId.HasValue)
                .Select(i => new { FoodId = i.FoodId!.Value, i.Quantity })
                .ToListAsync(ct);

            foreach (var item in items)
            {
                var fId = item.FoodId;
                var qty = item.Quantity;
                await _db.Foods
                    .Where(f => f.Id == fId)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(f => f.StockQuantity, f => f.StockQuantity + qty), ct);
            }
        }

        await tx.CommitAsync(ct);
        return await FindOrderByIdAsync(orderId, ct);
    }

    public async Task<MerchantAnalyticsDto> GetRestaurantAnalyticsAsync(int restaurantId, int year, CancellationToken ct = default)
    {
        var startOfYear = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var endOfYear = new DateTime(year + 1, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var totalOrders = await _db.Orders.CountAsync(o => o.RestaurantId == restaurantId, ct);
        var processingOrders = await _db.Orders.CountAsync(o => o.RestaurantId == restaurantId && o.Status == OrderStatuses.Processing, ct);
        var deliveringOrders = await _db.Orders.CountAsync(o => o.RestaurantId == restaurantId && o.Status == OrderStatuses.OutForDelivery, ct);
        var deliveredOrders = await _db.Orders.CountAsync(o => o.RestaurantId == restaurantId && o.Status == OrderStatuses.Delivered, ct);
        var cancelledOrders = await _db.Orders.CountAsync(o => o.RestaurantId == restaurantId && o.Status == OrderStatuses.Cancelled, ct);
        var totalFoods = await _db.Foods.CountAsync(f => f.RestaurantId == restaurantId, ct);

        var totalRevenueRaw = await _db.Orders
            .Where(o => o.RestaurantId == restaurantId &&
                        o.Status != OrderStatuses.Cancelled &&
                        (o.Payment || o.Status == OrderStatuses.Delivered))
            .Select(o => o.OriginalAmount ?? 0)
            .SumAsync(ct);

        var yearOrders = await _db.Orders
            .AsNoTracking()
            .Where(o => o.RestaurantId == restaurantId &&
                        o.Status != OrderStatuses.Cancelled &&
                        o.CreatedAt >= startOfYear &&
                        o.CreatedAt < endOfYear)
            .Select(o => new { o.CreatedAt, o.OriginalAmount, o.PaymentStatus, o.Status })
            .ToListAsync(ct);

        var monthlyBuckets = new double[12];
        foreach (var ord in yearOrders)
        {
            if (ord.PaymentStatus == PaymentStatuses.Paid || ord.Status == OrderStatuses.Delivered)
            {
                var idx = ord.CreatedAt.Month - 1;
                monthlyBuckets[idx] = Math.Round(monthlyBuckets[idx] + (ord.OriginalAmount ?? 0), 2, MidpointRounding.AwayFromZero);
            }
        }

        var monthlyRevenue = Enumerable.Range(0, 12)
            .Select(i => new MonthlyRevenuePointDto($"T{i + 1}", monthlyBuckets[i]))
            .ToList();

        var topDishes = await _db.OrderItems
            .AsNoTracking()
            .Where(oi => oi.Order.RestaurantId == restaurantId && oi.Order.Status != OrderStatuses.Cancelled)
            .GroupBy(oi => oi.FoodName)
            .Select(g => new { FoodName = g.Key, TotalQuantity = g.Sum(x => x.Quantity) })
            .OrderByDescending(x => x.TotalQuantity)
            .Take(5)
            .ToListAsync(ct);
        var merchantAnalyticsSummaryDto = new MerchantAnalyticsSummaryDto(
                totalOrders,
                processingOrders,
                deliveringOrders,
                deliveredOrders,
                cancelledOrders,
                totalFoods,
                Math.Round(totalRevenueRaw, 2, MidpointRounding.AwayFromZero));

        return new MerchantAnalyticsDto(
            merchantAnalyticsSummaryDto,
            monthlyRevenue,
            topDishes.Select(t => new MerchantTopDishDto(t.FoodName, t.TotalQuantity)).ToList());
    }

    public async Task<(IReadOnlyList<Review> Items, int Total)> FindReviewsByRestaurantAsync(int restaurantId, int page, int limit, CancellationToken ct = default)
    {
        var query = _db.Reviews
            .AsNoTracking()
            .Where(r => r.Food.RestaurantId == restaurantId);

        var total = await query.CountAsync(ct);
        var items = await query
            .Include(r => r.User)
            .Include(r => r.Food)
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * limit)
            .Take(limit)
            .ToListAsync(ct);

        return (items, total);
    }

    [GeneratedRegex("^#?ord-", RegexOptions.IgnoreCase)]
    private static partial Regex OrdPrefixRegex();
}
