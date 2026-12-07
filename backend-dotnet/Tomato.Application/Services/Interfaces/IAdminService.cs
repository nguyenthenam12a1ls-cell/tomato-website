using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface IAdminService
{
    Task<PagedItemsResult<AdminUserListItemDto>> ListUsersAsync(AdminUsersQueryRequest query, CancellationToken ct = default);
    Task<AdminUserActionDto> UpdateUserRoleAsync(int actorId, int targetUserId, string newRole, CancellationToken ct = default);
    Task<AdminUserActionDto> UpdateUserStatusAsync(int actorId, int targetUserId, string newStatus, CancellationToken ct = default);
    Task<AdminAssignedRestaurantDto> AssignRestaurantOwnerAsync(int actorId, int restaurantId, int? ownerId, CancellationToken ct = default);
    Task<AdminAssignedRestaurantDto> ReviewPartnerApprovalAsync(int actorId, int restaurantId, ReviewPartnerApprovalRequest request, CancellationToken ct = default);
    Task<PagedItemsResult<AdminOrderDto>> ListOrdersAsync(AdminOrdersQueryRequest query, CancellationToken ct = default);
    Task<OrderDto> UpdateOrderPaymentStatusAsync(int actorId, int orderId, string paymentStatus, CancellationToken ct = default);
    Task<AdminRefundResultDto> RefundOrderAsync(int actorId, int orderId, RefundOrderRequest request, CancellationToken ct = default);
    Task<AdminPaymentsPagedResult> ListPaymentsAsync(AdminOrdersQueryRequest query, CancellationToken ct = default);
    Task<PagedItemsResult<AdminReviewItemDto>> ListReviewsAsync(AdminReviewsQueryRequest query, CancellationToken ct = default);
    Task DeleteReviewAsync(int actorId, int reviewId, CancellationToken ct = default);
    Task<PagedItemsResult<AuditLogItemDto>> ListAuditLogsAsync(AuditLogsQueryRequest query, CancellationToken ct = default);
    Task<BusinessAnalyticsResponseDto> GetBusinessAnalyticsAsync(int? year, CancellationToken ct = default);
}
