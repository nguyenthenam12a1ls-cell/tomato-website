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
[Route("api/banners")]
[EnableRateLimiting("generalLimiter")]
public sealed class BannerController : ControllerBase
{
    private readonly IBannerService _bannerService;

    public BannerController(IBannerService bannerService)
    {
        _bannerService = bannerService;
    }

    [HttpGet]
    public async Task<IActionResult> ListPublicBanners([FromQuery] string? position, CancellationToken ct)
    {
        var list = await _bannerService.ListPublicBannersAsync(position, ct);
        return Ok(ApiResponse<IReadOnlyList<BannerDto>>.Ok("Lấy danh sách banner thành công", list));
    }

    [HttpGet("admin")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> ListAdminBanners(CancellationToken ct)
    {
        var list = await _bannerService.ListAllBannersAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<BannerDto>>.Ok("Lấy toàn bộ banner thành công", list));
    }

    [HttpPost]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> CreateBanner([FromForm] CreateBannerRequest request, IFormFile? image, CancellationToken ct)
    {
        var payload = image.ToUploadedPayload();
        try
        {
            var created = await _bannerService.CreateBannerAsync(request, payload, this.GetActorContext(), ct);
            return StatusCode(StatusCodes.Status201Created, ApiResponse<BannerDto>.Ok("Tạo banner thành công", created));
        }
        finally
        {
            if (payload is not null)
            {
                await payload.Content.DisposeAsync();
            }
        }
    }

    [HttpPut("{id}")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UpdateBanner(string id, [FromForm] UpdateBannerRequest request, IFormFile? image, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        var payload = image.ToUploadedPayload();
        try
        {
            var updated = await _bannerService.UpdateBannerAsync(parsedId, request, payload, this.GetActorContext(), ct);
            return Ok(ApiResponse<BannerDto>.Ok("Cập nhật banner thành công", updated));
        }
        finally
        {
            if (payload is not null)
            {
                await payload.Content.DisposeAsync();
            }
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> DeleteBanner(string id, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        await _bannerService.DeleteBannerAsync(parsedId, this.GetActorContext(), ct);
        return Ok(ApiResponse<object>.Ok("Xóa banner thành công"));
    }
}
