using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed class OrderRepository : IOrderRepository
{
    private readonly TomatoDbContext _db;

    public OrderRepository(TomatoDbContext db)
    {
        _db = db;
    }

    public async Task<Order?> FindByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.Orders.AsNoTracking().Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id, ct);
    }

    public async Task<Order?> FindByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct = default)
    {
        return await _db.Orders.AsNoTracking().Include(o => o.Items).FirstOrDefaultAsync(o => o.IdempotencyKey == idempotencyKey, ct);
    }

    public async Task<Order?> FindByPaymentTransactionIdAsync(string transactionId, CancellationToken ct = default)
    {
        return await _db.Orders.AsNoTracking().Include(o => o.Items).FirstOrDefaultAsync(o => o.PaymentTransactionId == transactionId, ct);
    }

    public async Task<IReadOnlyList<Food>> FindFoodsWithActiveSaleByIdsAsync(IReadOnlyList<int> ids, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        return await _db.Foods
            .AsNoTracking()
            .Where(f => ids.Contains(f.Id))
            .Include(f => f.FlashSales.Where(fs => fs.IsActive && fs.EndsAt > now))
            .ToListAsync(ct);
    }

    public async Task<Voucher?> FindVoucherByCodeAsync(string code, CancellationToken ct = default)
    {
        return await _db.Vouchers.AsNoTracking().FirstOrDefaultAsync(v => v.Code == code.ToUpperInvariant(), ct);
    }

    public async Task<bool> HasUserUsedVoucherAsync(int voucherId, int userId, CancellationToken ct = default)
    {
        return await _db.VoucherUsages.AsNoTracking().AnyAsync(vu => vu.VoucherId == voucherId && vu.UserId == userId, ct);
    }

    public async Task<Order> CreateOrderAndClearCartAsync(Order order, int userId, int? voucherId = null, int? voucherMaxUses = null, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        foreach (var item in order.Items)
        {
            if (!item.FoodId.HasValue)
            {
                continue;
            }

            var foodId = item.FoodId.Value;
            var qty = item.Quantity;
            var updatedRows = await _db.Foods
                .Where(f => f.Id == foodId && f.IsAvailable && f.StockQuantity >= qty)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(f => f.StockQuantity, f => f.StockQuantity - qty)
                    .SetProperty(f => f.UpdatedAt, DateTime.UtcNow), ct);

            if (updatedRows == 0)
            {
                throw new BusinessRuleException($"Món \"{item.FoodName}\" hiện không khả dụng hoặc không đủ tồn kho");
            }
        }

        try
        {
            await _db.Orders.AddAsync(order, ct);
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException dbEx) when (dbEx.InnerException is PostgresException pg &&
                                            pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException("Đơn hàng bị trùng lặp khóa giao dịch");
        }

        if (voucherId.HasValue)
        {
            var vId = voucherId.Value;
            var voucherQuery = _db.Vouchers.Where(v => v.Id == vId && v.IsActive);
            if (voucherMaxUses.HasValue)
            {
                var max = voucherMaxUses.Value;
                voucherQuery = voucherQuery.Where(v => v.UsedCount < max);
            }

            var voucherRows = await voucherQuery.ExecuteUpdateAsync(setters => setters
                .SetProperty(v => v.UsedCount, v => v.UsedCount + 1), ct);

            if (voucherRows == 0)
            {
                throw new BusinessRuleException("Mã giảm giá đã hết lượt sử dụng");
            }
            var voucherUsage = new VoucherUsage
            {
                VoucherId = vId,
                UserId = userId,
                OrderId = order.Id,
                UsedAt = DateTime.UtcNow
            };

            await _db.VoucherUsages.AddAsync(voucherUsage, ct);
            await _db.SaveChangesAsync(ct);
        }

        var cartId = await _db.Carts
            .Where(c => c.UserId == userId)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync(ct);

        if (cartId.HasValue)
        {
            var cId = cartId.Value;
            await _db.CartItems.Where(ci => ci.CartId == cId).ExecuteDeleteAsync(ct);
        }

        await tx.CommitAsync(ct);
        return order;
    }

    public async Task AttachPaymentTransactionAsync(int orderId, string transactionId, CancellationToken ct = default)
    {
        await _db.Orders
            .Where(o => o.Id == orderId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(o => o.PaymentTransactionId, transactionId)
                .SetProperty(o => o.UpdatedAt, DateTime.UtcNow), ct);
    }

    public async Task<IReadOnlyList<Order>> FindByUserIdAsync(int userId, string? status = null, CancellationToken ct = default)
    {
        var query = _db.Orders.AsNoTracking().Where(o => o.UserId == userId);
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(o => o.Status == status);
        }

        return await query.Include(o => o.Items).OrderByDescending(o => o.CreatedAt).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Order>> FindAllWithItemsAsync(string? status = null, CancellationToken ct = default)
    {
        var query = _db.Orders.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(o => o.Status == status);
        }

        return await query.Include(o => o.Items).OrderByDescending(o => o.CreatedAt).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Order>> FindRecentAsync(int limit = 10, CancellationToken ct = default)
    {
        return await _db.Orders.AsNoTracking()
            .Include(o => o.Items)
            .OrderByDescending(o => o.CreatedAt)
            .Take(limit)
            .ToListAsync(ct);
    }

    public async Task<(bool Updated, Order? Order)> MarkPaidAtomicAsync(int orderId, string targetStatus, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var rows = await _db.Orders
            .Where(o => o.Id == orderId && !o.Payment && o.Status != OrderStatuses.Cancelled)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(o => o.Payment, true)
                .SetProperty(o => o.PaymentStatus, PaymentStatuses.Paid)
                .SetProperty(o => o.Status, targetStatus)
                .SetProperty(o => o.UpdatedAt, now), ct);

        if (rows == 0)
        {
            return (false, null);
        }

        var order = await FindByIdAsync(orderId, ct);
        return (true, order);
    }

    public async Task UpdateStatusAsync(int orderId, string status, CancellationToken ct = default)
    {
        var rows = await _db.Orders
            .Where(o => o.Id == orderId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(o => o.Status, status)
                .SetProperty(o => o.UpdatedAt, DateTime.UtcNow), ct);

        if (rows == 0)
        {
            throw new EntityNotFoundException("Không tìm thấy đơn hàng");
        }
    }

    public async Task<bool> UpdateStatusTransitionAsync(int orderId, string newStatus, bool restoreStockAndVoucher, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var now = DateTime.UtcNow;

        var rows = newStatus == OrderStatuses.Cancelled
            ? await _db.Orders
                .Where(o => o.Id == orderId && o.Status != OrderStatuses.Cancelled && o.Status != OrderStatuses.Delivered)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(o => o.Status, newStatus)
                    .SetProperty(o => o.CancelledAt, now)
                    .SetProperty(o => o.CancelReason, "Admin cancelled order")
                    .SetProperty(o => o.UpdatedAt, now), ct)
            : await _db.Orders
                .Where(o => o.Id == orderId && o.Status != OrderStatuses.Cancelled && o.Status != OrderStatuses.Delivered)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(o => o.Status, newStatus)
                    .SetProperty(o => o.UpdatedAt, now), ct);

        if (rows == 0)
        {
            await tx.RollbackAsync(ct);
            return false;
        }

        if (restoreStockAndVoucher)
        {
            var items = await _db.OrderItems
                .AsNoTracking()
                .Where(i => i.OrderId == orderId && i.FoodId.HasValue)
                .Select(i => new OrderItem { FoodId = i.FoodId, Quantity = i.Quantity })
                .ToListAsync(ct);

            var voucherIds = await _db.VoucherUsages
                .AsNoTracking()
                .Where(vu => vu.OrderId == orderId)
                .Select(vu => vu.VoucherId)
                .ToListAsync(ct);

            await RestoreInventoryAndVoucherAsync(orderId, items, voucherIds, ct);
        }

        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<Order?> CancelAndRestoreStockAsync(int orderId, string cancelReason = "", CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var now = DateTime.UtcNow;

        // Conditional state transition FIRST so concurrent cancels cannot double-restore stock or voucher
        var rows = await _db.Orders
            .Where(o => o.Id == orderId && o.Status == OrderStatuses.Processing)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(o => o.Status, OrderStatuses.Cancelled)
                .SetProperty(o => o.CancelledAt, now)
                .SetProperty(o => o.CancelReason, cancelReason)
                .SetProperty(o => o.UpdatedAt, now), ct);

        if (rows == 0)
        {
            await tx.RollbackAsync(ct);
            return null;
        }

        var order = await _db.Orders.AsNoTracking().Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == orderId, ct);
        if (order is not null)
        {
            var voucherIds = await _db.VoucherUsages
                .AsNoTracking()
                .Where(vu => vu.OrderId == orderId)
                .Select(vu => vu.VoucherId)
                .ToListAsync(ct);

            await RestoreInventoryAndVoucherAsync(orderId, order.Items.ToList(), voucherIds, ct);
        }

        await tx.CommitAsync(ct);
        return order;
    }

    public async Task<bool> DeleteUnpaidAndRestoreStockAsync(int orderId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        // Load items & voucher usages before deleting order (OrderItem cascades on Order delete)
        var items = await _db.OrderItems
            .AsNoTracking()
            .Where(i => i.OrderId == orderId && i.FoodId.HasValue)
            .Select(i => new OrderItem { FoodId = i.FoodId, Quantity = i.Quantity })
            .ToListAsync(ct);

        var voucherIds = await _db.VoucherUsages
            .AsNoTracking()
            .Where(vu => vu.OrderId == orderId)
            .Select(vu => vu.VoucherId)
            .ToListAsync(ct);

        // Delete unpaid order conditionally first: Postgres row lock ensures at most 1 caller gets rows == 1
        var deletedRows = await _db.Orders
            .Where(o => o.Id == orderId && !o.Payment)
            .ExecuteDeleteAsync(ct);

        if (deletedRows == 0)
        {
            await tx.RollbackAsync(ct);
            return false;
        }

        await RestoreInventoryAndVoucherAsync(orderId, items, voucherIds, ct);

        await tx.CommitAsync(ct);
        return true;
    }

    private async Task RestoreInventoryAndVoucherAsync(int orderId, IReadOnlyList<OrderItem> items, IReadOnlyList<int> voucherIds, CancellationToken ct)
    {
        foreach (var item in items)
        {
            if (!item.FoodId.HasValue)
            {
                continue;
            }
            var fId = item.FoodId.Value;
            var qty = item.Quantity;
            await _db.Foods
                .Where(f => f.Id == fId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(f => f.StockQuantity, f => f.StockQuantity + qty), ct);
        }

        if (voucherIds.Count > 0)
        {
            await _db.VoucherUsages.Where(vu => vu.OrderId == orderId).ExecuteDeleteAsync(ct);
            foreach (var vId in voucherIds.Distinct())
            {
                await _db.Vouchers
                    .Where(v => v.Id == vId && v.UsedCount > 0)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(v => v.UsedCount, v => v.UsedCount - 1), ct);
            }
        }
    }

    public async Task<IReadOnlyList<int>> FindExpiredUnpaidOnlineOrderIdsAsync(DateTime cutoffUtc, int batchSize = 50, CancellationToken ct = default)
    {
        return await _db.Orders
            .AsNoTracking()
            .Where(o => !o.Payment &&
                        o.PaymentStatus == PaymentStatuses.Pending &&
                        o.PaymentMethod != PaymentMethods.Cod &&
                        o.CreatedAt < cutoffUtc)
            .OrderBy(o => o.CreatedAt)
            .Take(batchSize)
            .Select(o => o.Id)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Order>> FindPaidInRangeAsync(DateTime startUtc, DateTime endUtc, CancellationToken ct = default)
    {
        return await _db.Orders
            .AsNoTracking()
            .Where(o => o.Payment && o.CreatedAt >= startUtc && o.CreatedAt <= endUtc)
            .OrderBy(o => o.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<(int TotalOrders, int TotalUsers, double TotalRevenue)> GetStatsSummaryAsync(CancellationToken ct = default)
    {
        var totalOrders = await _db.Orders.CountAsync(ct);
        var totalUsers = await _db.Users.CountAsync(ct);
        var totalRevenue = await _db.Orders
            .Where(o => o.Payment)
            .Select(o => o.OriginalAmount ?? 0)
            .SumAsync(ct);

        return (totalOrders, totalUsers, totalRevenue);
    }

    public async Task<double> GetRevenueSumInRangeAsync(DateTime startUtc, DateTime endUtc, CancellationToken ct = default)
    {
        return await _db.Orders
            .Where(o => o.Payment && o.CreatedAt >= startUtc && o.CreatedAt <= endUtc)
            .Select(o => o.OriginalAmount ?? 0)
            .SumAsync(ct);
    }
}
