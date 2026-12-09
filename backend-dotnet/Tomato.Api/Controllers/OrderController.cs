using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Tomato.Api.Authorization;
using Tomato.Api.Extensions;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Services.Interfaces;

namespace Tomato.Api.Controllers;

[ApiController]
[Route("api/order")]
[EnableRateLimiting("generalLimiter")]
public sealed class OrderController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly IConfiguration _configuration;

    public OrderController(IOrderService orderService, IConfiguration configuration)
    {
        _orderService = orderService;
        _configuration = configuration;
    }

    [HttpPost("place")]
    [Authorize(Policy = AuthPolicies.AuthenticatedUser)]
    public async Task<IActionResult> PlaceOrder([FromBody] PlaceOrderRequest request, CancellationToken ct)
    {
        var frontendUrl = _configuration["FRONTEND_URL"] ?? "http://localhost:5173";
        var apiBaseUrl = $"{Request.Scheme}://{Request.Host}";
        var clientIp = Request.Headers["x-forwarded-for"].FirstOrDefault()
            ?? HttpContext.Connection.RemoteIpAddress?.ToString()
            ?? "127.0.0.1";

        var outcome = await _orderService.PlaceOrderAsync(
            this.GetCurrentUserId(),
            request,
            frontendUrl,
            apiBaseUrl,
            clientIp,
            ct);

        return Ok(ApiResponse<PlaceOrderPaymentPayload>.Ok(outcome.Message, outcome.Payload));
    }

    [HttpPost("verify")]
    [Authorize(Policy = AuthPolicies.AuthenticatedUser)]
    public async Task<IActionResult> VerifyOrder([FromBody] VerifyOrderRequest request, CancellationToken ct)
    {
        var isSuccess = ParseSuccessFlag(request.Success);
        var verified = await _orderService.VerifyOrderAsync(
            request.OrderId,
            isSuccess,
            this.GetCurrentUserId(),
            request.SessionId,
            ct);

        if (!verified)
        {
            return Ok(new
            {
                success = false,
                message = "Thanh toán thất bại hoặc đơn hàng đã bị hủy"
            });
        }

        return Ok(ApiResponse<object>.Ok("Thanh toán đơn hàng thành công"));
    }

    [HttpGet("vnpay_return")]
    public async Task<IActionResult> VnpayReturn(CancellationToken ct)
    {
        var frontendUrl = (_configuration["FRONTEND_URL"] ?? "http://localhost:5173").TrimEnd('/');
        var queryDict = Request.Query.ToDictionary(kv => kv.Key, kv => kv.Value.ToString());
        var paid = await _orderService.HandleVnpayReturnAsync(queryDict, ct);

        return Redirect(paid ? $"{frontendUrl}/myorders" : $"{frontendUrl}/cart");
    }

    [HttpGet("vnpay_ipn")]
    public async Task<IActionResult> VnpayIpn(CancellationToken ct)
    {
        var queryDict = Request.Query.ToDictionary(kv => kv.Key, kv => kv.Value.ToString());
        var ipnResult = await _orderService.HandleVnpayIpnAsync(queryDict, ct);
        return Ok(ipnResult);
    }

    [HttpPost("webhook/stripe")]
    public async Task<IActionResult> StripeWebhook(CancellationToken ct)
    {
        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var rawBody = await reader.ReadToEndAsync(ct);
        var sigHeader = Request.Headers["Stripe-Signature"].FirstOrDefault();

        await _orderService.HandleStripeWebhookAsync(rawBody, sigHeader, ct);
        return Ok(new { received = true });
    }

    [HttpPost("userorders")]
    [Authorize(Policy = AuthPolicies.AuthenticatedUser)]
    public async Task<IActionResult> UserOrders([FromBody] UserOrdersFilterRequest? request = null, CancellationToken ct = default)
    {
        var orders = await _orderService.GetUserOrdersAsync(this.GetCurrentUserId(), request?.Status, ct);
        return Ok(ApiResponse<IReadOnlyList<OrderDto>>.Ok("Lấy đơn hàng của user thành công", orders));
    }

    [HttpGet("list")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> ListOrders([FromQuery] string? status, CancellationToken ct)
    {
        var orders = await _orderService.GetAllOrdersAsync(status, ct);
        return Ok(ApiResponse<IReadOnlyList<OrderDto>>.Ok("Lấy danh sách đơn hàng thành công", orders));
    }

    [HttpPost("status")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> UpdateStatus([FromBody] UpdateOrderStatusRequest request, CancellationToken ct)
    {
        await _orderService.UpdateOrderStatusAsync(request.OrderId, request.Status, this.GetActorContext(), ct);
        return Ok(ApiResponse<object>.Ok("Đã cập nhật trạng thái"));
    }

    [HttpPost("{id}/cancel")]
    [Authorize(Policy = AuthPolicies.AuthenticatedUser)]
    public async Task<IActionResult> CancelOrder(string id, [FromBody] CancelOrderRequest? request = null, CancellationToken ct = default)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        await _orderService.CancelOrderAsync(parsedId, this.GetCurrentUserId(), request?.CancelReason ?? string.Empty, ct);
        return Ok(ApiResponse<object>.Ok("Đã hủy đơn hàng thành công"));
    }

    [HttpGet("stats")]
    [HttpGet("admin/stats")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> GetStats(CancellationToken ct)
    {
        var stats = await _orderService.GetStatsAsync(ct);
        return Ok(ApiResponse<OrderStatsDto>.Ok("Lấy thống kê thành công", stats));
    }

    [HttpGet("recent")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> GetRecentOrders(CancellationToken ct)
    {
        var orders = await _orderService.GetRecentOrdersAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<OrderDto>>.Ok("Lấy đơn hàng gần đây thành công", orders));
    }

    [HttpGet("monthly")]
    [HttpGet("admin/revenue/monthly")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> GetMonthlyRevenue([FromQuery] int? year, CancellationToken ct)
    {
        var data = await _orderService.GetMonthlyRevenueAsync(year, ct);
        return Ok(ApiResponse<IReadOnlyList<MonthlyRevenuePointDto>>.Ok("Thành công", data));
    }

    [HttpGet("quarterly")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> GetQuarterlyRevenue([FromQuery] int year, [FromQuery] int quarter, CancellationToken ct)
    {
        var targetYear = year > 2000 ? year : DateTime.UtcNow.Year;
        var targetQuarter = quarter is >= 1 and <= 4 ? quarter : 1;
        var data = await _orderService.GetQuarterlyRevenueAsync(targetYear, targetQuarter, ct);
        return Ok(ApiResponse<ChartDataDto>.Ok("Thành công", data));
    }

    [HttpGet("yearly")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> GetYearlyRevenue([FromQuery] int year, CancellationToken ct)
    {
        var targetYear = year > 2000 ? year : DateTime.UtcNow.Year;
        var data = await _orderService.GetYearlyRevenueAsync(targetYear, ct);
        return Ok(ApiResponse<YearlyRevenueResponseDto>.Ok("Thành công", data));
    }

    private static bool ParseSuccessFlag(object? value)
    {
        return value switch
    {
        bool b => b,
        JsonElement je when je.ValueKind == JsonValueKind.True => true,
        JsonElement je when je.ValueKind == JsonValueKind.String => string.Equals(je.GetString(), "true", StringComparison.OrdinalIgnoreCase),
        string s => string.Equals(s, "true", StringComparison.OrdinalIgnoreCase),
        _ => false
    };
    }
}
