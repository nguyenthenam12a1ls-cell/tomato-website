using System.Text.Json.Serialization;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.Interfaces.ExternalServices;

namespace Tomato.Application.DTOs.Responses;

public sealed record AdminUserRestaurantSummaryDto(int Id, string Name, bool IsOpen);

public sealed record AdminUserCountsDto(int Orders, int Reviews);

public sealed record AdminUserListItemDto(
    int Id,
    string Name,
    string Email,
    string Avatar,
    string Phone,
    string Province,
    string Role,
    string Status,
    DateTime CreatedAt,
    AdminUserRestaurantSummaryDto? Restaurant,
    [property: JsonPropertyName("_count")] AdminUserCountsDto Count);

public sealed record AdminUserActionDto(int Id, string Name, string Email, string Role, string Status);

public sealed record AdminRestaurantOwnerDto(int Id, string Name, string Email, string Role, string Status);

public sealed record AdminAssignedRestaurantDto(
    int Id,
    string Name,
    string Description,
    string Address,
    string Province,
    string District,
    string ApprovalStatus,
    DateTime? ApprovedAt,
    string RejectionReason,
    bool IsOpen,
    int? OwnerId,
    AdminRestaurantOwnerDto? Owner);

public sealed record AdminOrderUserSummaryDto(int Id, string Name, string Email);

public sealed record AdminOrderRestaurantSummaryDto(int Id, string Name);

public sealed record AdminOrderDto(
    int Id,
    int UserId,
    int? RestaurantId,
    double Amount,
    double Subtotal,
    double DeliveryFee,
    double VatAmount,
    double DiscountAmount,
    string VoucherCode,
    string Status,
    bool Payment,
    string PaymentStatus,
    string PaymentMethod,
    string? PaymentTransactionId,
    string? IdempotencyKey,
    double? OriginalAmount,
    string Currency,
    string Note,
    DateTime? CancelledAt,
    string CancelReason,
    string RefundReason,
    double? RefundedAmount,
    DateTime? RefundedAt,
    string FirstName,
    string LastName,
    string Email,
    string Street,
    string City,
    string State,
    string Zipcode,
    string Country,
    string Phone,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    OrderAddressDto Address,
    IReadOnlyList<OrderItemDto> Items,
    AdminOrderUserSummaryDto? User,
    AdminOrderRestaurantSummaryDto? Restaurant);

public sealed record AdminPaymentSummaryDto(
    int PaidCount,
    int PendingCount,
    int RefundedCount,
    int FailedCount,
    [property: JsonPropertyName("totalPaidUSD")] double TotalPaidUsd);

public sealed record AdminPaymentsPagedResult(
    IReadOnlyList<AdminOrderDto> Items,
    PaginationMeta Pagination,
    AdminPaymentSummaryDto Summary);

public sealed record AdminRefundResultDto(OrderDto Order, PaymentRefundResult? GatewayRefund);

public sealed record AdminReviewFoodSummaryDto(
    int Id,
    string Name,
    string Image,
    AdminOrderRestaurantSummaryDto? Restaurant);

public sealed record AdminReviewItemDto(
    int Id,
    int Rating,
    string Comment,
    int UserId,
    int FoodId,
    DateTime CreatedAt,
    AdminOrderUserSummaryDto? User,
    AdminReviewFoodSummaryDto? Food);

public sealed record AuditLogActorDto(int Id, string Name, string Email, string Role);

public sealed record AuditLogItemDto(
    int Id,
    int? ActorId,
    string ActorRole,
    string Action,
    string Entity,
    string EntityId,
    string Metadata,
    DateTime CreatedAt,
    AuditLogActorDto? Actor);

public sealed record BusinessAnalyticsSummaryDto(
    int TotalOrders,
    int DeliveredOrders,
    int CancelledOrders,
    double CancellationRatePercent,
    [property: JsonPropertyName("grossRevenueUSD")] double GrossRevenueUsd,
    [property: JsonPropertyName("platformCommissionUSD")] double PlatformCommissionUsd);

public sealed record QuarterlyRevenuePointDto(
    string Quarter,
    [property: JsonPropertyName("revenueUSD")] double RevenueUsd);

public sealed record RestaurantRevenueBreakdownDto(
    int RestaurantId,
    string RestaurantName,
    double CommissionRate,
    int TotalOrders,
    int DeliveredOrders,
    int CancelledOrders,
    [property: JsonPropertyName("gmvUSD")] double GmvUsd,
    [property: JsonPropertyName("commissionEarnedUSD")] double CommissionEarnedUsd);

public sealed record BusinessAnalyticsResponseDto(
    int Year,
    BusinessAnalyticsSummaryDto Summary,
    IReadOnlyList<QuarterlyRevenuePointDto> QuarterlyRevenue,
    IReadOnlyList<RestaurantRevenueBreakdownDto> RevenueByRestaurant,
    IReadOnlyList<MerchantTopDishDto> TopDishes);
