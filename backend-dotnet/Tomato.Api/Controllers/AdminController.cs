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
[Route("api/admin")]
[EnableRateLimiting("generalLimiter")]
[Authorize(Policy = AuthPolicies.AdminOnly)]
public sealed class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly IRestaurantService _restaurantService;
    private readonly ITicketService _ticketService;
    private readonly IMediaService _mediaService;

    public AdminController(
        IAdminService adminService,
        IRestaurantService restaurantService,
        ITicketService ticketService,
        IMediaService mediaService)
    {
        _adminService = adminService;
        _restaurantService = restaurantService;
        _ticketService = ticketService;
        _mediaService = mediaService;
    }

    [HttpGet("users")]
    public async Task<IActionResult> ListUsers([FromQuery] AdminUsersQueryRequest query, CancellationToken ct)
    {
        var result = await _adminService.ListUsersAsync(query, ct);
        return Ok(ApiResponse<PagedItemsResult<AdminUserListItemDto>>.Ok("Lấy danh sách người dùng thành công", result));
    }

    [HttpPatch("users/{id}/role")]
    public async Task<IActionResult> UpdateUserRole(string id, [FromBody] UpdateUserRoleRequest request, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        var updated = await _adminService.UpdateUserRoleAsync(this.GetCurrentUserId(), parsedId, request.Role, ct);
        return Ok(ApiResponse<AdminUserActionDto>.Ok("Cập nhật vai trò thành công", updated));
    }

    [HttpPatch("users/{id}/status")]
    public async Task<IActionResult> UpdateUserStatus(string id, [FromBody] UpdateUserStatusRequest request, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        var updated = await _adminService.UpdateUserStatusAsync(this.GetCurrentUserId(), parsedId, request.Status, ct);
        return Ok(ApiResponse<AdminUserActionDto>.Ok("Cập nhật trạng thái tài khoản thành công", updated));
    }

    [HttpGet("restaurants")]
    public async Task<IActionResult> ListAdminRestaurants([FromQuery] string? approvalStatus, CancellationToken ct)
    {
        var list = await _restaurantService.GetAllForAdminAsync(approvalStatus, ct);
        return Ok(ApiResponse<IReadOnlyList<RestaurantDto>>.Ok("Lấy toàn bộ danh sách nhà hàng thành công", list));
    }

    [HttpPost("restaurants/{id}/assign-owner")]
    public async Task<IActionResult> AssignRestaurantOwner(string id, [FromBody] AssignRestaurantOwnerRequest? request, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        var updated = await _adminService.AssignRestaurantOwnerAsync(this.GetCurrentUserId(), parsedId, request?.OwnerId, ct);
        return Ok(ApiResponse<AdminAssignedRestaurantDto>.Ok("Cập nhật đối tác quản lý nhà hàng thành công", updated));
    }

    [HttpPatch("restaurants/{id}/approval")]
    public async Task<IActionResult> ReviewPartnerApproval(string id, [FromBody] ReviewPartnerApprovalRequest request, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        var updated = await _adminService.ReviewPartnerApprovalAsync(this.GetCurrentUserId(), parsedId, request, ct);
        return Ok(ApiResponse<AdminAssignedRestaurantDto>.Ok("Cập nhật trạng thái phê duyệt đối tác thành công", updated));
    }

    [HttpGet("orders")]
    public async Task<IActionResult> ListAdminOrders([FromQuery] AdminOrdersQueryRequest query, CancellationToken ct)
    {
        var result = await _adminService.ListOrdersAsync(query, ct);
        return Ok(ApiResponse<PagedItemsResult<AdminOrderDto>>.Ok("Lấy danh sách đơn hàng thành công", result));
    }

    [HttpPatch("orders/{id}/payment-status")]
    public async Task<IActionResult> UpdateOrderPaymentStatus(
        string id,
        [FromBody] UpdateOrderPaymentStatusRequest request,
        CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        var updated = await _adminService.UpdateOrderPaymentStatusAsync(this.GetCurrentUserId(), parsedId, request.PaymentStatus, ct);
        return Ok(ApiResponse<OrderDto>.Ok("Cập nhật trạng thái thanh toán thành công", updated));
    }

    [HttpPost("orders/{id}/refund")]
    public async Task<IActionResult> RefundOrder(string id, [FromBody] RefundOrderRequest? request, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        var result = await _adminService.RefundOrderAsync(this.GetCurrentUserId(), parsedId, request ?? new(), ct);
        return Ok(ApiResponse<AdminRefundResultDto>.Ok("Xử lý hoàn tiền đơn hàng thành công", result));
    }

    [HttpGet("payments")]
    public async Task<IActionResult> ListPayments([FromQuery] AdminOrdersQueryRequest query, CancellationToken ct)
    {
        var result = await _adminService.ListPaymentsAsync(query, ct);
        return Ok(ApiResponse<AdminPaymentsPagedResult>.Ok("Lấy lịch sử giao dịch thành công", result));
    }

    [HttpGet("reviews")]
    public async Task<IActionResult> ListReviews([FromQuery] AdminReviewsQueryRequest query, CancellationToken ct)
    {
        var result = await _adminService.ListReviewsAsync(query, ct);
        return Ok(ApiResponse<PagedItemsResult<AdminReviewItemDto>>.Ok("Lấy danh sách đánh giá thành công", result));
    }

    [HttpDelete("reviews/{id}")]
    public async Task<IActionResult> DeleteReview(string id, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        await _adminService.DeleteReviewAsync(this.GetCurrentUserId(), parsedId, ct);
        return Ok(ApiResponse<object>.Ok("Đã xóa đánh giá"));
    }

    [HttpGet("tickets")]
    public async Task<IActionResult> ListAdminTickets([FromQuery] AdminTicketsQueryRequest query, CancellationToken ct)
    {
        var result = await _ticketService.ListAdminTicketsAsync(query, ct);
        return Ok(ApiResponse<PagedItemsResult<SupportTicketDto>>.Ok("Lấy danh sách khiếu nại & hỗ trợ thành công", result));
    }

    [HttpPatch("tickets/{id}")]
    public async Task<IActionResult> ResolveAdminTicket(string id, [FromBody] ResolveTicketRequest request, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        var updated = await _ticketService.ResolveTicketAsync(this.GetCurrentUserId(), parsedId, request, ct);
        return Ok(ApiResponse<SupportTicketDto>.Ok("Cập nhật xử lý ticket thành công", updated));
    }

    [HttpGet("analytics")]
    public async Task<IActionResult> GetBusinessAnalytics([FromQuery] int? year, CancellationToken ct)
    {
        var data = await _adminService.GetBusinessAnalyticsAsync(year, ct);
        return Ok(ApiResponse<BusinessAnalyticsResponseDto>.Ok("Lấy báo cáo phân tích kinh doanh thành công", data));
    }

    [HttpGet("media")]
    public async Task<IActionResult> ListMediaFiles(CancellationToken ct)
    {
        var files = await _mediaService.ListFilesAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<MediaFileItemDto>>.Ok("Lấy thư viện Media thành công", files));
    }

    [HttpPost("media/upload")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadMediaFile(IFormFile? image, CancellationToken ct)
    {
        var payload = image.ToUploadedPayload();
        if (payload is not null)
        {
            await using var _ = payload.Content;
            var uploaded = await _mediaService.UploadMediaAsync(payload, this.GetActorContext(), ct);
            return StatusCode(StatusCodes.Status201Created,
                ApiResponse<MediaUploadResultDto>.Ok("Tải ảnh lên thư viện Media thành công", uploaded));
        }

        var emptyResult = await _mediaService.UploadMediaAsync(null, this.GetActorContext(), ct);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<MediaUploadResultDto>.Ok("Tải ảnh lên thư viện Media thành công", emptyResult));
    }

    [HttpDelete("media/{filename}")]
    public async Task<IActionResult> DeleteMediaFile(string filename, [FromQuery] string? force, CancellationToken ct)
    {
        var forceDelete = string.Equals(force, "true", StringComparison.OrdinalIgnoreCase);
        var result = await _mediaService.DeleteMediaFileAsync(filename, forceDelete, this.GetActorContext(), ct);
        return Ok(ApiResponse<MediaDeleteResultDto>.Ok("Đã xóa ảnh khỏi thư viện Media", result));
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> ListAuditLogs([FromQuery] AuditLogsQueryRequest query, CancellationToken ct)
    {
        var result = await _adminService.ListAuditLogsAsync(query, ct);
        return Ok(ApiResponse<PagedItemsResult<AuditLogItemDto>>.Ok("Lấy nhật ký hệ thống thành công", result));
    }
}
