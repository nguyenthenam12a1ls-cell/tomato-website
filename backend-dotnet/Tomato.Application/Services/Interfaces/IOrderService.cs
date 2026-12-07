using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface IOrderService
{
    Task<PlaceOrderOutcome> PlaceOrderAsync(
        int userId,
        PlaceOrderRequest request,
        string frontendBaseUrl,
        string apiBaseUrl,
        string clientIp,
        CancellationToken ct = default);
    Task<bool> VerifyOrderAsync(int orderId, bool isSuccess, int? currentUserId = null, string? sessionId = null, CancellationToken ct = default);
    Task<bool> HandleVnpayReturnAsync(IReadOnlyDictionary<string, string> queryParams, CancellationToken ct = default);
    Task<VnpayIpnResultDto> HandleVnpayIpnAsync(IReadOnlyDictionary<string, string> queryParams, CancellationToken ct = default);
    Task HandleStripeWebhookAsync(string rawBody, string? signatureHeader, CancellationToken ct = default);
    Task<IReadOnlyList<OrderDto>> GetUserOrdersAsync(int userId, string? status = null, CancellationToken ct = default);
    Task<IReadOnlyList<OrderDto>> GetAllOrdersAsync(string? status = null, CancellationToken ct = default);
    Task UpdateOrderStatusAsync(int orderId, string status, ActorContext actor, CancellationToken ct = default);
    Task CancelOrderAsync(int orderId, int userId, string cancelReason = "", CancellationToken ct = default);
    Task<OrderStatsDto> GetStatsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<OrderDto>> GetRecentOrdersAsync(CancellationToken ct = default);
    Task<IReadOnlyList<MonthlyRevenuePointDto>> GetMonthlyRevenueAsync(int? year, CancellationToken ct = default);
    Task<ChartDataDto> GetQuarterlyRevenueAsync(int year, int quarter, CancellationToken ct = default);
    Task<YearlyRevenueResponseDto> GetYearlyRevenueAsync(int year, CancellationToken ct = default);
    Task<int> CleanupExpiredUnpaidOnlineOrdersAsync(TimeSpan maxAge, CancellationToken ct = default);
}
