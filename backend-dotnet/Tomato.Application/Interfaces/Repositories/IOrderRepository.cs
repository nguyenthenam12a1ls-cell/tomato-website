using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public interface IOrderRepository
{
    Task<Order?> FindByIdAsync(int id, CancellationToken ct = default);
    Task<Order?> FindByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct = default);
    Task<Order?> FindByPaymentTransactionIdAsync(string transactionId, CancellationToken ct = default);
    Task<IReadOnlyList<Food>> FindFoodsWithActiveSaleByIdsAsync(IReadOnlyList<int> ids, CancellationToken ct = default);
    Task<Voucher?> FindVoucherByCodeAsync(string code, CancellationToken ct = default);
    Task<bool> HasUserUsedVoucherAsync(int voucherId, int userId, CancellationToken ct = default);
    Task<Order> CreateOrderAndClearCartAsync(Order order, int userId, int? voucherId = null, int? voucherMaxUses = null, CancellationToken ct = default);
    Task AttachPaymentTransactionAsync(int orderId, string transactionId, CancellationToken ct = default);
    Task<IReadOnlyList<Order>> FindByUserIdAsync(int userId, string? status = null, CancellationToken ct = default);
    Task<IReadOnlyList<Order>> FindAllWithItemsAsync(string? status = null, CancellationToken ct = default);
    Task<IReadOnlyList<Order>> FindRecentAsync(int limit = 10, CancellationToken ct = default);
    Task<(bool Updated, Order? Order)> MarkPaidAtomicAsync(int orderId, string targetStatus, CancellationToken ct = default);
    Task UpdateStatusAsync(int orderId, string status, CancellationToken ct = default);
    Task<bool> UpdateStatusTransitionAsync(int orderId, string newStatus, bool restoreStockAndVoucher, CancellationToken ct = default);
    Task<Order?> CancelAndRestoreStockAsync(int orderId, string cancelReason = "", CancellationToken ct = default);
    Task<bool> DeleteUnpaidAndRestoreStockAsync(int orderId, CancellationToken ct = default);
    Task<IReadOnlyList<int>> FindExpiredUnpaidOnlineOrderIdsAsync(DateTime cutoffUtc, int batchSize = 50, CancellationToken ct = default);
    Task<IReadOnlyList<Order>> FindPaidInRangeAsync(DateTime startUtc, DateTime endUtc, CancellationToken ct = default);
    Task<(int TotalOrders, int TotalUsers, double TotalRevenue)> GetStatsSummaryAsync(CancellationToken ct = default);
    Task<double> GetRevenueSumInRangeAsync(DateTime startUtc, DateTime endUtc, CancellationToken ct = default);
}
