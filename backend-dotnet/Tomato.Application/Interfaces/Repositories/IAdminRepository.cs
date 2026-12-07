using Tomato.Application.DTOs.Responses;
using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public sealed record AdminUserListRow(
    User User,
    AdminUserRestaurantSummaryDto? Restaurant,
    int OrdersCount,
    int ReviewsCount);

public sealed record AdminOrderListRow(
    Order Order,
    AdminOrderUserSummaryDto? User,
    AdminOrderRestaurantSummaryDto? Restaurant);

public sealed record AdminReviewListRow(
    Review Review,
    AdminOrderUserSummaryDto? User,
    AdminReviewFoodSummaryDto? Food);

public sealed record AdminTopDishRaw(string FoodName, int TotalQuantity);

public sealed record AdminAnalyticsRawData(
    int Year,
    IReadOnlyList<Restaurant> Restaurants,
    IReadOnlyList<Order> YearOrders,
    IReadOnlyList<AdminTopDishRaw> TopDishes);

public interface IAdminRepository
{
    Task<User?> FindUserByIdAsync(int id, CancellationToken ct = default);
    Task<(IReadOnlyList<AdminUserListRow> Items, int Total)> FindUsersPaginatedAsync(
        int page, int limit, string? search, string? role, string? status, CancellationToken ct = default);
    Task<AdminUserActionDto> UpdateUserRoleAsync(int userId, string role, CancellationToken ct = default);
    Task<AdminUserActionDto> UpdateUserStatusAsync(int userId, string status, CancellationToken ct = default);

    Task<Restaurant?> FindRestaurantByIdAsync(int id, CancellationToken ct = default);
    Task<Restaurant?> FindRestaurantByOwnerIdAsync(int ownerId, CancellationToken ct = default);
    Task<AdminAssignedRestaurantDto> AssignRestaurantOwnerTxAsync(int restaurantId, int? ownerId, bool promoteToMerchant, CancellationToken ct = default);
    Task<AdminAssignedRestaurantDto> UpdatePartnerApprovalTxAsync(
        int restaurantId, string approvalStatus, string rejectionReason, int? ownerId, bool approve, CancellationToken ct = default);

    Task<(IReadOnlyList<AdminOrderListRow> Items, int Total)> FindOrdersPaginatedAsync(
        int page, int limit, string? search, string? status, string? paymentStatus, string? paymentMethod, CancellationToken ct = default);
    Task<Order?> FindOrderByIdAsync(int orderId, CancellationToken ct = default);
    Task<bool> TryBeginRefundAsync(int orderId, CancellationToken ct = default);
    Task RevertRefundClaimAsync(int orderId, string previousPaymentStatus, bool previousIsPaid, CancellationToken ct = default);
    Task<Order> UpdateOrderPaymentStatusAsync(
        int orderId,
        string paymentStatus,
        bool isPaid,
        string? refundReason = null,
        double? refundedAmount = null,
        DateTime? refundedAt = null,
        CancellationToken ct = default);
    Task<AdminPaymentSummaryDto> GetPaymentSummaryAsync(CancellationToken ct = default);

    Task<(IReadOnlyList<AdminReviewListRow> Items, int Total)> FindReviewsPaginatedAsync(
        int page, int limit, string? search, int? rating, CancellationToken ct = default);
    Task<Review?> FindReviewByIdAsync(int id, CancellationToken ct = default);
    Task DeleteReviewByIdAsync(Review review, CancellationToken ct = default);

    Task<AdminAnalyticsRawData> GetBusinessAnalyticsRawDataAsync(int year, CancellationToken ct = default);
    Task<IReadOnlyDictionary<string, List<string>>> CollectMediaReferencesAsync(CancellationToken ct = default);
}
