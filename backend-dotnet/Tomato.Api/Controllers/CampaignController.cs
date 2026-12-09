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
[Route("api/campaigns")]
[EnableRateLimiting("generalLimiter")]
public sealed class CampaignController : ControllerBase
{
    private readonly ICampaignService _campaignService;

    public CampaignController(ICampaignService campaignService)
    {
        _campaignService = campaignService;
    }

    [HttpGet("active")]
    public async Task<IActionResult> ListActiveCampaigns(CancellationToken ct)
    {
        var list = await _campaignService.ListActiveCampaignsAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<CampaignDto>>.Ok("Lấy chiến dịch đang chạy thành công", list));
    }

    [HttpGet("admin")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> ListAdminCampaigns(CancellationToken ct)
    {
        var list = await _campaignService.ListAllCampaignsAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<CampaignDto>>.Ok("Lấy danh sách chiến dịch thành công", list));
    }

    [HttpPost("admin")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> CreateCampaign([FromBody] UpsertCampaignRequest request, CancellationToken ct)
    {
        var created = await _campaignService.CreateCampaignAsync(request, this.GetActorContext(), ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<CampaignDto>.Ok("Tạo chiến dịch thành công", created));
    }

    [HttpPut("admin/{id}")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> UpdateCampaign(string id, [FromBody] UpsertCampaignRequest request, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        var updated = await _campaignService.UpdateCampaignAsync(parsedId, request, this.GetActorContext(), ct);
        return Ok(ApiResponse<CampaignDto>.Ok("Cập nhật chiến dịch thành công", updated));
    }

    [HttpDelete("admin/{id}")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> DeleteCampaign(string id, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        await _campaignService.DeleteCampaignAsync(parsedId, this.GetActorContext(), ct);
        return Ok(ApiResponse<object>.Ok("Xóa chiến dịch thành công"));
    }
}
