using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed partial class AdminRepository : IAdminRepository
{
    private readonly TomatoDbContext _db;

    public AdminRepository(TomatoDbContext db)
    {
        _db = db;
    }

    public async Task<User?> FindUserByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.Users.AsNoTracking().Include(u => u.Restaurant).FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    public async Task<(IReadOnlyList<AdminUserListRow> Items, int Total)> FindUsersPaginatedAsync(int page, int limit, string? search, string? role, string? status, CancellationToken ct = default)
    {
        var query = _db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(role))
        {
            query = query.Where(u => u.Role == role);
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(u => u.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim().ToLower();
            query = query.Where(u =>
                u.Name.ToLower().Contains(q) ||
                u.Email.ToLower().Contains(q) ||
                u.Phone.ToLower().Contains(q));
        }

        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * limit)
            .Take(limit)
            .Select(u => new
            {
                User = u,
                Restaurant = u.Restaurant == null
                    ? null
                    : new AdminUserRestaurantSummaryDto(u.Restaurant.Id, u.Restaurant.Name, u.Restaurant.IsOpen),
                OrdersCount = u.Orders.Count,
                ReviewsCount = u.Reviews.Count
            })
            .ToListAsync(ct);

        var mapped = rows.Select(x => new AdminUserListRow(x.User, x.Restaurant, x.OrdersCount, x.ReviewsCount)).ToList();
        return (mapped, total);
    }

    public async Task<AdminUserActionDto> UpdateUserRoleAsync(int userId, string role, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstAsync(u => u.Id == userId, ct);
        user.Role = role;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return new AdminUserActionDto(user.Id, user.Name, user.Email, user.Role, user.Status);
    }

    public async Task<AdminUserActionDto> UpdateUserStatusAsync(int userId, string status, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstAsync(u => u.Id == userId, ct);
        user.Status = status;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return new AdminUserActionDto(user.Id, user.Name, user.Email, user.Role, user.Status);
    }

    public async Task<Restaurant?> FindRestaurantByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.Restaurants.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct);
    }

    public async Task<Restaurant?> FindRestaurantByOwnerIdAsync(int ownerId, CancellationToken ct = default)
    {
        return await _db.Restaurants.AsNoTracking().FirstOrDefaultAsync(r => r.OwnerId == ownerId, ct);
    }

    public async Task<AdminAssignedRestaurantDto> AssignRestaurantOwnerTxAsync(int restaurantId, int? ownerId, bool promoteToMerchant, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var now = DateTime.UtcNow;

        if (ownerId.HasValue && promoteToMerchant)
        {
            await _db.Users
                .Where(u => u.Id == ownerId.Value)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.Role, UserRoles.Merchant).SetProperty(u => u.UpdatedAt, now), ct);
        }

        await _db.Restaurants
            .Where(r => r.Id == restaurantId)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.OwnerId, ownerId).SetProperty(r => r.UpdatedAt, now), ct);

        await tx.CommitAsync(ct);
        return await LoadAssignedRestaurantDtoAsync(restaurantId, ct);
    }

    public async Task<AdminAssignedRestaurantDto> UpdatePartnerApprovalTxAsync(int restaurantId, string approvalStatus, string rejectionReason, int? ownerId, bool approve, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var now = DateTime.UtcNow;

        if (approve && ownerId.HasValue)
        {
            await _db.Users
                .Where(u => u.Id == ownerId.Value && u.Role == UserRoles.User)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.Role, UserRoles.Merchant).SetProperty(u => u.UpdatedAt, now), ct);
        }

        var restaurant = await _db.Restaurants.FirstAsync(r => r.Id == restaurantId, ct);
        restaurant.ApprovalStatus = approvalStatus;
        restaurant.RejectionReason = approve ? string.Empty : rejectionReason.Trim();
        restaurant.IsOpen = approve;
        if (approve)
        {
            restaurant.ApprovedAt = now;
        }
        restaurant.UpdatedAt = now;

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await LoadAssignedRestaurantDtoAsync(restaurantId, ct);
    }

    public async Task<(IReadOnlyList<AdminOrderListRow> Items, int Total)> FindOrdersPaginatedAsync(int page, int limit, string? search, string? status, string? paymentStatus, string? paymentMethod, CancellationToken ct = default)
    {
        var query = _db.Orders.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(o => o.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(paymentStatus))
        {
            query = query.Where(o => o.PaymentStatus == paymentStatus);
        }
        if (!string.IsNullOrWhiteSpace(paymentMethod))
        {
            query = query.Where(o => o.PaymentMethod == paymentMethod);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim();
            var qLower = q.ToLower();
            var stripped = OrdPrefixRegex().Replace(q, string.Empty);
            var hasNumeric = int.TryParse(stripped, out var numericId) && numericId > 0;

            query = query.Where(o =>
                o.Email.ToLower().Contains(qLower) ||
                o.FirstName.ToLower().Contains(qLower) ||
                o.LastName.ToLower().Contains(qLower) ||
                o.Phone.ToLower().Contains(qLower) ||
                (hasNumeric && o.Id == numericId));
        }

        var total = await query.CountAsync(ct);
        var orders = await query
            .Include(o => o.Items)
            .Include(o => o.User)
            .Include(o => o.Restaurant)
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * limit)
            .Take(limit)
            .ToListAsync(ct);

        var items = orders.Select(o => new AdminOrderListRow(
            o,
            o.User is null ? null : new AdminOrderUserSummaryDto(o.User.Id, o.User.Name, o.User.Email),
            o.Restaurant is null ? null : new AdminOrderRestaurantSummaryDto(o.Restaurant.Id, o.Restaurant.Name))).ToList();

        return (items, total);
    }

    public async Task<Order?> FindOrderByIdAsync(int orderId, CancellationToken ct = default)
    {
        return await _db.Orders.AsNoTracking().Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == orderId, ct);
    }

    public async Task<bool> TryBeginRefundAsync(int orderId, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var rows = await _db.Orders
            .Where(o => o.Id == orderId &&
                        o.PaymentStatus != PaymentStatuses.Refunded &&
                        o.PaymentStatus != "refunding")
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.PaymentStatus, "refunding")
                .SetProperty(o => o.UpdatedAt, now), ct);
        return rows > 0;
    }

    public async Task RevertRefundClaimAsync(int orderId, string previousPaymentStatus, bool previousIsPaid, CancellationToken ct = default)
    {
        await _db.Orders
            .Where(o => o.Id == orderId && o.PaymentStatus == "refunding")
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.PaymentStatus, previousPaymentStatus)
                .SetProperty(o => o.Payment, previousIsPaid)
                .SetProperty(o => o.UpdatedAt, DateTime.UtcNow), ct);
    }

    public async Task<Order> UpdateOrderPaymentStatusAsync(int orderId, string paymentStatus, bool isPaid, string? refundReason = null, double? refundedAmount = null, DateTime? refundedAt = null, CancellationToken ct = default)
    {
        var order = await _db.Orders.Include(o => o.Items).FirstAsync(o => o.Id == orderId, ct);
        order.PaymentStatus = paymentStatus;
        order.Payment = isPaid;
        if (refundReason is not null)
        {
            order.RefundReason = refundReason;
        }
        if (refundedAmount.HasValue)
        {
            order.RefundedAmount = refundedAmount;
        }
        if (refundedAt.HasValue)
        {
            order.RefundedAt = refundedAt;
        }
        order.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return order;
    }

    public async Task<AdminPaymentSummaryDto> GetPaymentSummaryAsync(CancellationToken ct = default)
    {
        var paidCount = await _db.Orders.CountAsync(o => o.PaymentStatus == PaymentStatuses.Paid, ct);
        var pendingCount = await _db.Orders.CountAsync(o => o.PaymentStatus == PaymentStatuses.Pending, ct);
        var refundedCount = await _db.Orders.CountAsync(o => o.PaymentStatus == PaymentStatuses.Refunded, ct);
        var failedCount = await _db.Orders.CountAsync(o => o.PaymentStatus == PaymentStatuses.Failed, ct);
        var totalPaidUsd = await _db.Orders
            .Where(o => o.PaymentStatus == PaymentStatuses.Paid)
            .Select(o => o.OriginalAmount ?? 0)
            .SumAsync(ct);

        return new AdminPaymentSummaryDto(
            paidCount, pendingCount, refundedCount, failedCount, Math.Round(totalPaidUsd, 2, MidpointRounding.AwayFromZero));
    }

    public async Task<(IReadOnlyList<AdminReviewListRow> Items, int Total)> FindReviewsPaginatedAsync(int page, int limit, string? search, int? rating, CancellationToken ct = default)
    {
        var query = _db.Reviews.AsNoTracking();
        if (rating.HasValue && rating.Value > 0)
        {
            query = query.Where(r => r.Rating == rating.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim().ToLower();
            query = query.Where(r =>
                r.Comment.ToLower().Contains(q) ||
                r.User.Name.ToLower().Contains(q) ||
                r.Food.Name.ToLower().Contains(q));
        }

        var total = await query.CountAsync(ct);
        var rows = await query
            .Include(r => r.User)
            .Include(r => r.Food).ThenInclude(f => f.Restaurant)
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * limit)
            .Take(limit)
            .ToListAsync(ct);

        var items = rows.Select(r => new AdminReviewListRow(
            r,
            r.User is null ? null : new AdminOrderUserSummaryDto(r.User.Id, r.User.Name, r.User.Email),
            r.Food is null
                ? null
                : new AdminReviewFoodSummaryDto(
                    r.Food.Id,
                    r.Food.Name,
                    r.Food.Image,
                    r.Food.Restaurant is null ? null : new AdminOrderRestaurantSummaryDto(r.Food.Restaurant.Id, r.Food.Restaurant.Name))))
            .ToList();

        return (items, total);
    }

    public async Task<Review?> FindReviewByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id, ct);
    }

    public async Task DeleteReviewByIdAsync(Review review, CancellationToken ct = default)
    {
        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<AdminAnalyticsRawData> GetBusinessAnalyticsRawDataAsync(int year, CancellationToken ct = default)
    {
        var startOfYear = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var endOfYear = new DateTime(year + 1, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var restaurants = await _db.Restaurants.AsNoTracking().ToListAsync(ct);
        var orders = await _db.Orders.AsNoTracking()
            .Where(o => o.CreatedAt >= startOfYear && o.CreatedAt < endOfYear)
            .ToListAsync(ct);
        var topDishesRaw = await _db.OrderItems.AsNoTracking()
            .Where(oi => oi.Order.Status != OrderStatuses.Cancelled)
            .GroupBy(oi => oi.FoodName)
            .Select(g => new { FoodName = g.Key, TotalQuantity = g.Sum(x => x.Quantity) })
            .OrderByDescending(x => x.TotalQuantity)
            .Take(10)
            .ToListAsync(ct);

        var topDishes = topDishesRaw.Select(x => new AdminTopDishRaw(x.FoodName, x.TotalQuantity)).ToList();

        return new AdminAnalyticsRawData(year, restaurants, orders, topDishes);
    }

    public async Task<IReadOnlyDictionary<string, List<string>>> CollectMediaReferencesAsync(CancellationToken ct = default)
    {
        var map = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        void AddRef(string? filename, string label)
        {
            if (string.IsNullOrWhiteSpace(filename))
            {
                return;
            }
            var key = Path.GetFileName(filename.Trim());
            if (string.IsNullOrWhiteSpace(key))
            {
                return;
            }
            if (!map.TryGetValue(key, out var list))
            {
                list = [];
                map[key] = list;
            }
            list.Add(label);
        }

        try
        {
            var foods = await _db.Foods.AsNoTracking().Select(f => new { f.Name, f.Image }).ToListAsync(ct);
            foreach (var f in foods)
            {
                AddRef(f.Image, $"Food: {f.Name}");
            }

            var restaurants = await _db.Restaurants.AsNoTracking().Select(r => new { r.Name, r.Image, r.Logo }).ToListAsync(ct);
            foreach (var r in restaurants)
            {
                AddRef(r.Image, $"Restaurant Cover: {r.Name}");
                AddRef(r.Logo, $"Restaurant Logo: {r.Name}");
            }

            var banners = await _db.Banners.AsNoTracking().Select(b => new { b.Title, b.Image }).ToListAsync(ct);
            foreach (var b in banners)
            {
                AddRef(b.Image, $"Banner: {b.Title}");
            }

            var users = await _db.Users.AsNoTracking().Where(u => u.Avatar != "").Select(u => new { u.Id, u.Avatar }).ToListAsync(ct);
            foreach (var u in users)
            {
                AddRef(u.Avatar, $"User Avatar #{u.Id}");
            }
        }
        catch
        {
            // Resilient fallback
        }

        return map;
    }

    private async Task<AdminAssignedRestaurantDto> LoadAssignedRestaurantDtoAsync(int restaurantId, CancellationToken ct)
    {
        var r = await _db.Restaurants.AsNoTracking().Include(x => x.Owner).FirstAsync(x => x.Id == restaurantId, ct);
        return new AdminAssignedRestaurantDto(
            r.Id,
            r.Name,
            r.Description,
            r.Address,
            r.Province,
            r.District,
            r.ApprovalStatus,
            r.ApprovedAt,
            r.RejectionReason,
            r.IsOpen,
            r.OwnerId,
            r.Owner is null
                ? null
                : new AdminRestaurantOwnerDto(r.Owner.Id, r.Owner.Name, r.Owner.Email, r.Owner.Role, r.Owner.Status));
    }

    [GeneratedRegex("^#?ord-", RegexOptions.IgnoreCase)]
    private static partial Regex OrdPrefixRegex();
}
