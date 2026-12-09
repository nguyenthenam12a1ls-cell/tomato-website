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
[Route("api/restaurant")]
[EnableRateLimiting("generalLimiter")]
public sealed class RestaurantController : ControllerBase
{
    private readonly IRestaurantService _restaurantService;

    public RestaurantController(IRestaurantService restaurantService)
    {
        _restaurantService = restaurantService;
    }

    [HttpGet("list")]
    public async Task<IActionResult> ListRestaurants(CancellationToken ct)
    {
        var restaurants = await _restaurantService.GetPublicApprovedAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<RestaurantDto>>.Ok("Lấy danh sách nhà hàng thành công", restaurants));
    }

    [HttpGet("collections")]
    public async Task<IActionResult> GetCollections(CancellationToken ct)
    {
        var collections = await _restaurantService.GetCollectionsAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<RestaurantCollectionDto>>.Ok("Lấy bộ sưu tập nhà hàng thành công", collections));
    }

    [HttpGet("nearby")]
    public async Task<IActionResult> GetNearbyRestaurants([FromQuery] NearbyRestaurantsQuery query, CancellationToken ct)
    {
        var result = await _restaurantService.GetNearbyRestaurantsAsync(query, ct);
        return Ok(ApiResponse<NearbyRestaurantsResponseDto>.Ok("Tìm kiếm nhà hàng theo khu vực thành công", result));
    }

    [HttpGet("{id}/highlights")]
    public async Task<IActionResult> GetRestaurantHighlights(string id, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        var highlights = await _restaurantService.GetRestaurantHighlightsAsync(parsedId, ct);
        return Ok(ApiResponse<RestaurantHighlightsDto>.Ok("Lấy món nổi bật của nhà hàng thành công", highlights));
    }

    [HttpGet("my-application")]
    [Authorize(Policy = AuthPolicies.AuthenticatedUser)]
    public async Task<IActionResult> GetMyPartnerApplication(CancellationToken ct)
    {
        var result = await _restaurantService.GetMyPartnerApplicationAsync(this.GetCurrentUserId(), ct);
        return Ok(ApiResponse<RestaurantDto?>.Ok("Lấy thông tin đăng ký đối tác thành công", result));
    }

    [HttpPost("apply")]
    [Authorize(Policy = AuthPolicies.AuthenticatedUser)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> ApplyPartner([FromForm] ApplyPartnerRequest request, IFormFile? image, IFormFile? logo, CancellationToken ct)
    {
        var imagePayload = image.ToUploadedPayload();
        var logoPayload = logo.ToUploadedPayload();
        try
        {
            var result = await _restaurantService.ApplyPartnerAsync(
                this.GetCurrentUserId(),
                request,
                imagePayload,
                logoPayload,
                ct);
            return StatusCode(StatusCodes.Status201Created,
                ApiResponse<RestaurantDto>.Ok("Gửi hồ sơ đăng ký đối tác thành công! Vui lòng chờ Admin phê duyệt.", result));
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

    [HttpGet("{id}")]
    public async Task<IActionResult> GetRestaurant(string id, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        var restaurant = await _restaurantService.GetRestaurantByIdAsync(parsedId, ct);
        return Ok(ApiResponse<RestaurantDto>.Ok("Lấy thông tin nhà hàng thành công", restaurant));
    }

    [HttpPost("add")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> AddRestaurant([FromForm] CreateRestaurantRequest request, IFormFile? image, IFormFile? logo, CancellationToken ct)
    {
        var imagePayload = image.ToUploadedPayload();
        var logoPayload = logo.ToUploadedPayload();
        try
        {
            var result = await _restaurantService.CreateRestaurantAsync(
                request,
                imagePayload,
                logoPayload,
                this.GetActorContext(),
                ct);
            return Ok(ApiResponse<RestaurantDto>.Ok("Thêm nhà hàng thành công", result));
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

    [HttpPost("update")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UpdateRestaurant([FromForm] UpdateRestaurantRequest request, IFormFile? image, IFormFile? logo, CancellationToken ct)
    {
        var imagePayload = image.ToUploadedPayload();
        var logoPayload = logo.ToUploadedPayload();
        try
        {
            var result = await _restaurantService.UpdateRestaurantAsync(
                request,
                imagePayload,
                logoPayload,
                this.GetActorContext(),
                ct);
            return Ok(ApiResponse<RestaurantDto>.Ok("Cập nhật nhà hàng thành công", result));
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

    [HttpPost("remove")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> RemoveRestaurant([FromBody] RemoveRestaurantRequest request, CancellationToken ct)
    {
        var id = request.Id ?? -1;
        await _restaurantService.DeleteRestaurantAsync(id, this.GetActorContext(), ct);
        return Ok(ApiResponse<object>.Ok("Xóa nhà hàng thành công"));
    }
}
