using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.ExternalServices;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Mappings;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Constants;
using Tomato.Domain.Exceptions;

namespace Tomato.Application.Services.Implementations;

public sealed class AdminService : IAdminService
{
    private static readonly HashSet<string> AllowedRoles = new(StringComparer.Ordinal)
    {
        UserRoles.User, UserRoles.Admin, UserRoles.Merchant
    };

    private static readonly HashSet<string> AllowedUserStatuses = new(StringComparer.Ordinal)
    {
        UserStatuses.Active, UserStatuses.Blocked
    };

    private static readonly HashSet<string> AllowedPaymentStatuses = new(StringComparer.Ordinal)
    {
        PaymentStatuses.Pending, PaymentStatuses.Paid, PaymentStatuses.Failed, PaymentStatuses.Refunded
    };

    private static readonly HashSet<string> AllowedApprovals = new(StringComparer.Ordinal)
    {
        ApprovalStatuses.Approved, ApprovalStatuses.Rejected, ApprovalStatuses.Pending, "suspended"
    };

    private readonly IAdminRepository _adminRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IAuditLogQueryRepository _auditLogQueryRepository;
    private readonly IPaymentClientFactory _paymentClientFactory;
    private readonly ICacheService _cache;

    public AdminService(IAdminRepository adminRepository, IAuditLogRepository auditLogRepository, IAuditLogQueryRepository auditLogQueryRepository, IPaymentClientFactory paymentClientFactory, ICacheService cache)
    {
        _adminRepository = adminRepository;
        _auditLogRepository = auditLogRepository;
        _auditLogQueryRepository = auditLogQueryRepository;
        _paymentClientFactory = paymentClientFactory;
        _cache = cache;
    }

    public async Task<PagedItemsResult<AdminUserListItemDto>> ListUsersAsync(AdminUsersQueryRequest query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var limit = Math.Clamp(query.Limit, 1, 100);
        var (rows, total) = await _adminRepository.FindUsersPaginatedAsync(page, limit, query.Search, query.Role, query.Status, ct);

        var items = rows.Select(r => new AdminUserListItemDto(
            r.User.Id,
            r.User.Name,
            r.User.Email,
            r.User.Avatar,
            r.User.Phone,
            r.User.Province,
            r.User.Role,
            r.User.Status,
            r.User.CreatedAt,
            r.Restaurant,
            new AdminUserCountsDto(r.OrdersCount, r.ReviewsCount))).ToList();

        return new PagedItemsResult<AdminUserListItemDto>(items, BuildMeta(page, limit, total));
    }

    public async Task<AdminUserActionDto> UpdateUserRoleAsync(int actorId, int targetUserId, string newRole, CancellationToken ct = default)
    {
        if (targetUserId <= 0)
        {
            throw new BusinessRuleException("ID người dùng không hợp lệ");
        }
        if (!AllowedRoles.Contains(newRole))
        {
            throw new BusinessRuleException("Vai trò không hợp lệ");
        }
        if (actorId == targetUserId && newRole != UserRoles.Admin)
        {
            throw new BusinessRuleException("Không thể tự hạ quyền Quản trị viên của chính mình");
        }

        var existing = await _adminRepository.FindUserByIdAsync(targetUserId, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy người dùng");

        var updated = await _adminRepository.UpdateUserRoleAsync(targetUserId, newRole, ct);

        await _auditLogRepository.LogActionAsync(
            actorId,
            UserRoles.Admin,
            "USER_ROLE_UPDATE",
            "User",
            targetUserId.ToString(),
            new { previousRole = existing.Role, newRole },
            ct);

        return updated;
    }

    public async Task<AdminUserActionDto> UpdateUserStatusAsync(int actorId, int targetUserId, string newStatus, CancellationToken ct = default)
    {
        if (targetUserId <= 0)
        {
            throw new BusinessRuleException("ID người dùng không hợp lệ");
        }
        if (!AllowedUserStatuses.Contains(newStatus))
        {
            throw new BusinessRuleException("Trạng thái tài khoản không hợp lệ");
        }
        if (actorId == targetUserId && newStatus == UserStatuses.Blocked)
        {
            throw new BusinessRuleException("Không thể tự khóa tài khoản Quản trị viên của chính mình");
        }

        var existing = await _adminRepository.FindUserByIdAsync(targetUserId, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy người dùng");

        var updated = await _adminRepository.UpdateUserStatusAsync(targetUserId, newStatus, ct);

        await _auditLogRepository.LogActionAsync(
            actorId,
            UserRoles.Admin,
            "USER_STATUS_UPDATE",
            "User",
            targetUserId.ToString(),
            new { previousStatus = existing.Status, newStatus },
            ct);

        return updated;
    }

    public async Task<AdminAssignedRestaurantDto> AssignRestaurantOwnerAsync(int actorId, int restaurantId, int? ownerId, CancellationToken ct = default)
    {
        if (restaurantId <= 0)
        {
            throw new BusinessRuleException("ID nhà hàng không hợp lệ");
        }

        var restaurant = await _adminRepository.FindRestaurantByIdAsync(restaurantId, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy nhà hàng");

        if (!ownerId.HasValue || ownerId.Value <= 0)
        {
            var unassigned = await _adminRepository.AssignRestaurantOwnerTxAsync(restaurantId, null, false, ct);
            await _cache.RemoveAsync(CacheKeys.RestaurantsAll, ct);
            await _auditLogRepository.LogActionAsync(
                actorId,
                UserRoles.Admin,
                "RESTAURANT_OWNER_UNASSIGN",
                "Restaurant",
                restaurantId.ToString(),
                new { previousOwnerId = restaurant.OwnerId },
                ct);
            return unassigned;
        }

        var ownerUser = await _adminRepository.FindUserByIdAsync(ownerId.Value, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy tài khoản đối tác");

        if (string.Equals(ownerUser.Status, UserStatuses.Blocked, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException("Không thể gán tài khoản đang bị khóa làm chủ nhà hàng");
        }

        var existingOwned = await _adminRepository.FindRestaurantByOwnerIdAsync(ownerId.Value, ct);
        if (existingOwned is not null && existingOwned.Id != restaurantId)
        {
            throw new ConflictException($"Tài khoản này đang quản lý nhà hàng \"{existingOwned.Name}\". Hãy gỡ liên kết cũ trước.");
        }

        var promoteToMerchant = string.Equals(ownerUser.Role, UserRoles.User, StringComparison.Ordinal);
        var updated = await _adminRepository.AssignRestaurantOwnerTxAsync(restaurantId, ownerId.Value, promoteToMerchant, ct);
        await _cache.RemoveAsync(CacheKeys.RestaurantsAll, ct);

        await _auditLogRepository.LogActionAsync(
            actorId,
            UserRoles.Admin,
            "RESTAURANT_OWNER_ASSIGN",
            "Restaurant",
            restaurantId.ToString(),
            new { ownerId = ownerId.Value, promotedToMerchant = promoteToMerchant },
            ct);

        return updated;
    }

    public async Task<AdminAssignedRestaurantDto> ReviewPartnerApprovalAsync(int actorId, int restaurantId, ReviewPartnerApprovalRequest request, CancellationToken ct = default)
    {
        if (restaurantId <= 0)
        {
            throw new BusinessRuleException("ID nhà hàng không hợp lệ");
        }
        if (!AllowedApprovals.Contains(request.Decision))
        {
            throw new BusinessRuleException("Trạng thái phê duyệt không hợp lệ");
        }

        var restaurant = await _adminRepository.FindRestaurantByIdAsync(restaurantId, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy nhà hàng");

        var isApprove = request.Decision == ApprovalStatuses.Approved;
        var updated = await _adminRepository.UpdatePartnerApprovalTxAsync(
            restaurantId,
            request.Decision,
            request.Reason ?? string.Empty,
            restaurant.OwnerId,
            isApprove,
            ct);

        await _cache.RemoveAsync(CacheKeys.RestaurantsAll, ct);

        await _auditLogRepository.LogActionAsync(
            actorId,
            UserRoles.Admin,
            isApprove ? "PARTNER_APPROVE" : $"PARTNER_{request.Decision.ToUpperInvariant()}",
            "Restaurant",
            restaurantId.ToString(),
            new { request.Decision, request.Reason, restaurant.OwnerId },
            ct);

        return updated;
    }

    public async Task<PagedItemsResult<AdminOrderDto>> ListOrdersAsync(AdminOrdersQueryRequest query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var limit = Math.Clamp(query.Limit, 1, 100);
        var (rows, total) = await _adminRepository.FindOrdersPaginatedAsync(
            page, limit, query.Search, query.Status, query.PaymentStatus, query.PaymentMethod, ct);

        return new PagedItemsResult<AdminOrderDto>(
            rows.Select(r => r.ToAdminDto()).ToList(),
            BuildMeta(page, limit, total));
    }

    public async Task<OrderDto> UpdateOrderPaymentStatusAsync(int actorId, int orderId, string paymentStatus, CancellationToken ct = default)
    {
        if (orderId <= 0)
        {
            throw new BusinessRuleException("ID đơn hàng không hợp lệ");
        }
        if (!AllowedPaymentStatuses.Contains(paymentStatus))
        {
            throw new BusinessRuleException("Trạng thái thanh toán không hợp lệ");
        }

        var existing = await _adminRepository.FindOrderByIdAsync(orderId, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy đơn hàng");

        var isPaid = paymentStatus == PaymentStatuses.Paid;
        var updated = await _adminRepository.UpdateOrderPaymentStatusAsync(orderId, paymentStatus, isPaid, ct: ct);

        await _auditLogRepository.LogActionAsync(
            actorId,
            UserRoles.Admin,
            "ORDER_PAYMENT_STATUS_UPDATE",
            "Order",
            orderId.ToString(),
            new { previousPaymentStatus = existing.PaymentStatus, newPaymentStatus = paymentStatus },
            ct);

        return updated.ToDto();
    }

    public async Task<AdminRefundResultDto> RefundOrderAsync(int actorId, int orderId, RefundOrderRequest request, CancellationToken ct = default)
    {
        if (orderId <= 0)
        {
            throw new BusinessRuleException("ID đơn hàng không hợp lệ");
        }

        var order = await _adminRepository.FindOrderByIdAsync(orderId, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy đơn hàng");

        if (order.PaymentStatus == PaymentStatuses.Refunded)
        {
            throw new BusinessRuleException("Đơn hàng này đã được hoàn tiền trước đó");
        }

        // Atomic row-level claim prevents concurrent admin requests from issuing duplicate refunds
        if (!await _adminRepository.TryBeginRefundAsync(orderId, ct))
        {
            throw new BusinessRuleException("Đơn hàng này đã được hoàn tiền hoặc đang được xử lý hoàn tiền");
        }

        try
        {
            var refundAmountUsd = request.Amount.HasValue && request.Amount.Value > 0
                ? request.Amount.Value
                : (order.OriginalAmount ?? 0);

            PaymentRefundResult? gatewayRefund = null;
            if (string.Equals(order.PaymentMethod, PaymentMethods.Stripe, StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(order.PaymentTransactionId))
            {
                var stripeClient = _paymentClientFactory.GetClient(PaymentMethods.Stripe);
                gatewayRefund = await stripeClient.RefundAsync(
                    order.PaymentTransactionId,
                    refundAmountUsd > 0 ? refundAmountUsd : null,
                    ct);
            }

            var reason = string.IsNullOrWhiteSpace(request.Reason) ? "Admin issued refund" : request.Reason.Trim();
            var finalRefunded = gatewayRefund?.AmountUsd ?? refundAmountUsd;

            var updated = await _adminRepository.UpdateOrderPaymentStatusAsync(
                orderId,
                PaymentStatuses.Refunded,
                false,
                reason,
                finalRefunded,
                DateTime.UtcNow,
                ct);

            await _auditLogRepository.LogActionAsync(
                actorId,
                UserRoles.Admin,
                "ORDER_REFUND",
                "Order",
                orderId.ToString(),
                new { reason, refundedAmount = updated.RefundedAmount, gatewayRefundId = gatewayRefund?.RefundId },
                ct);

            return new AdminRefundResultDto(updated.ToDto(), gatewayRefund);
        }
        catch
        {
            await _adminRepository.RevertRefundClaimAsync(orderId, order.PaymentStatus, order.Payment, CancellationToken.None);
            throw;
        }
    }

    public async Task<AdminPaymentsPagedResult> ListPaymentsAsync(AdminOrdersQueryRequest query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var limit = Math.Clamp(query.Limit, 1, 100);
        var (rows, total) = await _adminRepository.FindOrdersPaginatedAsync(
            page, limit, query.Search, query.Status, query.PaymentStatus, query.PaymentMethod, ct);
        var summary = await _adminRepository.GetPaymentSummaryAsync(ct);

        return new AdminPaymentsPagedResult(
            rows.Select(r => r.ToAdminDto()).ToList(),
            BuildMeta(page, limit, total),
            summary);
    }

    public async Task<PagedItemsResult<AdminReviewItemDto>> ListReviewsAsync(AdminReviewsQueryRequest query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var limit = Math.Clamp(query.Limit, 1, 100);
        var (rows, total) = await _adminRepository.FindReviewsPaginatedAsync(page, limit, query.Search, query.Rating, ct);

        var items = rows.Select(r => new AdminReviewItemDto(
            r.Review.Id,
            r.Review.Rating,
            r.Review.Comment,
            r.Review.UserId,
            r.Review.FoodId,
            r.Review.CreatedAt,
            r.User,
            r.Food)).ToList();

        return new PagedItemsResult<AdminReviewItemDto>(items, BuildMeta(page, limit, total));
    }

    public async Task DeleteReviewAsync(int actorId, int reviewId, CancellationToken ct = default)
    {
        if (reviewId <= 0)
        {
            throw new BusinessRuleException("ID đánh giá không hợp lệ");
        }
        var existing = await _adminRepository.FindReviewByIdAsync(reviewId, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy đánh giá");

        await _adminRepository.DeleteReviewByIdAsync(existing, ct);

        await _auditLogRepository.LogActionAsync(
            actorId,
            UserRoles.Admin,
            "REVIEW_DELETE",
            "Review",
            reviewId.ToString(),
            new { existing.FoodId, existing.UserId, existing.Rating },
            ct);
    }

    public async Task<PagedItemsResult<AuditLogItemDto>> ListAuditLogsAsync(AuditLogsQueryRequest query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var limit = Math.Clamp(query.Limit, 1, 100);
        var (items, total) = await _auditLogQueryRepository.FindPaginatedAsync(
            page, limit, query.Entity, query.Action, query.Search, ct);
        return new PagedItemsResult<AuditLogItemDto>(items, BuildMeta(page, limit, total));
    }

    public async Task<BusinessAnalyticsResponseDto> GetBusinessAnalyticsAsync(int? year, CancellationToken ct = default)
    {
        var targetYear = year.HasValue && year.Value > 2000 ? year.Value : DateTime.UtcNow.Year;
        var raw = await _adminRepository.GetBusinessAnalyticsRawDataAsync(targetYear, ct);

        var map = raw.Restaurants.ToDictionary(
            r => r.Id,
            r => new MutableRestaurantBreakdown(r.Id, r.Name, r.CommissionRate));

        var quarterly = new double[4];
        var totalOrders = 0;
        var deliveredOrders = 0;
        var cancelledOrders = 0;
        double grossRevenue = 0;
        double platformCommission = 0;

        foreach (var ord in raw.YearOrders)
        {
            totalOrders++;
            var isCancelled = ord.Status == OrderStatuses.Cancelled;
            var isPaidOrDelivered = !isCancelled &&
                (ord.Payment || ord.PaymentStatus == PaymentStatuses.Paid || ord.Status == OrderStatuses.Delivered);
            var usdVal = ord.OriginalAmount ?? 0;

            if (ord.Status == OrderStatuses.Delivered)
            {
                deliveredOrders++;
            }
            if (isCancelled)
            {
                cancelledOrders++;
            }

            if (isPaidOrDelivered)
            {
                grossRevenue += usdVal;
                var qIdx = (ord.CreatedAt.Month - 1) / 3;
                quarterly[qIdx] += usdVal;
            }

            if (ord.RestaurantId.HasValue && map.TryGetValue(ord.RestaurantId.Value, out var entry))
            {
                entry.TotalOrders++;
                if (ord.Status == OrderStatuses.Delivered)
                {
                    entry.DeliveredOrders++;
                }
                if (isCancelled)
                {
                    entry.CancelledOrders++;
                }
                if (isPaidOrDelivered)
                {
                    entry.GmvUsd = Math.Round(entry.GmvUsd + usdVal, 2, MidpointRounding.AwayFromZero);
                    var fee = Math.Round((usdVal * entry.CommissionRate) / 100.0, 2, MidpointRounding.AwayFromZero);
                    entry.CommissionEarnedUsd = Math.Round(entry.CommissionEarnedUsd + fee, 2, MidpointRounding.AwayFromZero);
                    platformCommission += fee;
                }
            }
        }

        var ratePct = totalOrders > 0 ? Math.Round((cancelledOrders / (double)totalOrders) * 100.0, 1, MidpointRounding.AwayFromZero) : 0;
        var businessAnalyticsSummaryDto = new BusinessAnalyticsSummaryDto(
                totalOrders,
                deliveredOrders,
                cancelledOrders,
                ratePct,
                Math.Round(grossRevenue, 2, MidpointRounding.AwayFromZero),
                Math.Round(platformCommission, 2, MidpointRounding.AwayFromZero));

        return new BusinessAnalyticsResponseDto(
            targetYear,
            businessAnalyticsSummaryDto,
            quarterly.Select((rev, i) => new QuarterlyRevenuePointDto($"Q{i + 1}", Math.Round(rev, 2, MidpointRounding.AwayFromZero))).ToList(),
            map.Values
                .OrderByDescending(x => x.GmvUsd)
                .Select(x => new RestaurantRevenueBreakdownDto(
                    x.RestaurantId, x.RestaurantName, x.CommissionRate, x.TotalOrders, x.DeliveredOrders, x.CancelledOrders, x.GmvUsd, x.CommissionEarnedUsd))
                .ToList(),
            raw.TopDishes.Select(d => new MerchantTopDishDto(d.FoodName, d.TotalQuantity)).ToList());
    }

    private static PaginationMeta BuildMeta(int page, int limit, int total)
    {
        return new()
    {
        Page = page,
        Limit = limit,
        Total = total,
        TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)limit))
    };
    }

    private sealed class MutableRestaurantBreakdown(int restaurantId, string restaurantName, double commissionRate)
    {
        public int RestaurantId { get; } = restaurantId;
        public string RestaurantName { get; } = restaurantName;
        public double CommissionRate { get; } = commissionRate;
        public int TotalOrders { get; set; }
        public int DeliveredOrders { get; set; }
        public int CancelledOrders { get; set; }
        public double GmvUsd { get; set; }
        public double CommissionEarnedUsd { get; set; }
    }
}
