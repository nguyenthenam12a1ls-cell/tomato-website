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
[Route("api/merchant")]
[EnableRateLimiting("generalLimiter")]
[Authorize(Policy = AuthPolicies.MerchantOnly)]
public sealed class MerchantController : ControllerBase
{
    private readonly IMerchantService _merchantService;

    public MerchantController(IMerchantService merchantService)
    {
        _merchantService = merchantService;
    }

    [HttpGet("restaurant")]
    public async Task<IActionResult> GetMerchantRestaurant(CancellationToken ct)
    {
        var profile = await _merchantService.GetProfileAsync(
            this.GetCurrentUserId(),
            this.GetMerchantRestaurantId(),
            ct);
        return Ok(ApiResponse<MerchantProfileResponseDto>.Ok("Lấy thông tin nhà hàng đối tác thành công", profile));
    }

    [HttpPut("restaurant")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UpdateMerchantRestaurant([FromForm] UpdateMerchantRestaurantRequest request, IFormFile? image, IFormFile? logo, CancellationToken ct)
    {
        var imagePayload = image.ToUploadedPayload();
        var logoPayload = logo.ToUploadedPayload();
        try
        {
            var updated = await _merchantService.UpdateRestaurantAsync(
                this.GetCurrentUserId(),
                this.GetMerchantRestaurantId(),
                request,
                imagePayload,
                logoPayload,
                ct);
            return Ok(ApiResponse<RestaurantDto>.Ok("Cập nhật thông tin nhà hàng thành công", updated));
        }
        finally
        {
            if (imagePayload is not null)
            {
                await imagePayload.Content.DisposeAsync();
            }
            if (logoPayload is not null)
            {
                await logoPayload.Content.DisposeAsync();
            }
        }
    }

    [HttpGet("foods")]
    public async Task<IActionResult> ListMerchantFoods(CancellationToken ct)
    {
        var foods = await _merchantService.ListFoodsAsync(this.GetMerchantRestaurantId(), ct);
        return Ok(ApiResponse<IReadOnlyList<MerchantFoodDto>>.Ok("Lấy thực đơn nhà hàng thành công", foods));
    }

    [HttpPost("foods")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> CreateMerchantFood([FromForm] AddFoodRequest request, IFormFile? image, CancellationToken ct)
    {
        var payload = image.ToUploadedPayload();
        try
        {
            var created = await _merchantService.CreateFoodAsync(
                this.GetCurrentUserId(),
                this.GetMerchantRestaurantId(),
                request,
                payload,
                ct);
            return StatusCode(StatusCodes.Status201Created, ApiResponse<FoodDto>.Ok("Thêm món ăn thành công", created));
        }
        finally
        {
            if (payload is not null)
            {
                await payload.Content.DisposeAsync();
            }
        }
    }

    [HttpPut("foods/{id}")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UpdateMerchantFood(string id, [FromForm] UpdateFoodRequest request, IFormFile? image, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        var payload = image.ToUploadedPayload();
        try
        {
            var updated = await _merchantService.UpdateFoodAsync(
                this.GetCurrentUserId(),
                this.GetMerchantRestaurantId(),
                parsedId,
                request,
                payload,
                ct);
            return Ok(ApiResponse<FoodDto>.Ok("Cập nhật món ăn thành công", updated));
        }
        finally
        {
            if (payload is not null)
            {
                await payload.Content.DisposeAsync();
            }
        }
    }

    [HttpPatch("foods/{id}/inventory")]
    public async Task<IActionResult> UpdateMerchantFoodInventory(string id, [FromBody] UpdateMerchantInventoryRequest request, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        var updated = await _merchantService.UpdateFoodInventoryAsync(
            this.GetCurrentUserId(),
            this.GetMerchantRestaurantId(),
            parsedId,
            request,
            ct);
        return Ok(ApiResponse<MerchantInventoryFoodDto>.Ok("Cập nhật tồn kho thành công", updated));
    }

    [HttpDelete("foods/{id}")]
    public async Task<IActionResult> DeleteMerchantFood(string id, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        await _merchantService.DeleteFoodAsync(
            this.GetCurrentUserId(),
            this.GetMerchantRestaurantId(),
            parsedId,
            ct);
        return Ok(ApiResponse<object>.Ok("Đã xóa món ăn"));
    }

    [HttpGet("orders")]
    public async Task<IActionResult> ListMerchantOrders([FromQuery] MerchantOrdersQueryRequest query, CancellationToken ct)
    {
        var result = await _merchantService.ListOrdersAsync(this.GetMerchantRestaurantId(), query, ct);
        return Ok(ApiResponse<PagedItemsResult<OrderDto>>.Ok("Lấy danh sách đơn hàng thành công", result));
    }

    [HttpPatch("orders/{id}/status")]
    public async Task<IActionResult> UpdateMerchantOrderStatus(string id, [FromBody] UpdateMerchantOrderStatusRequest request, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        var updated = await _merchantService.UpdateOrderStatusAsync(
            this.GetCurrentUserId(),
            this.GetMerchantRestaurantId(),
            parsedId,
            request.Status,
            ct);
        return Ok(ApiResponse<OrderDto>.Ok("Cập nhật trạng thái đơn hàng thành công", updated));
    }

    [HttpGet("analytics")]
    public async Task<IActionResult> GetMerchantAnalytics([FromQuery] int? year, CancellationToken ct)
    {
        var analytics = await _merchantService.GetAnalyticsAsync(this.GetMerchantRestaurantId(), year, ct);
        return Ok(ApiResponse<MerchantAnalyticsDto>.Ok("Lấy thống kê doanh thu thành công", analytics));
    }

    [HttpGet("reviews")]
    public async Task<IActionResult> ListMerchantReviews([FromQuery] MerchantReviewsQueryRequest query, CancellationToken ct)
    {
        var result = await _merchantService.ListReviewsAsync(this.GetMerchantRestaurantId(), query, ct);
        return Ok(ApiResponse<PagedItemsResult<MerchantReviewItemDto>>.Ok("Lấy danh sách đánh giá thành công", result));
    }
}
