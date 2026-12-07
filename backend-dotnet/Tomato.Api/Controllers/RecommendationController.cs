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
[Route("api/recommendations")]
[EnableRateLimiting("generalLimiter")]
[Authorize(Policy = AuthPolicies.AuthenticatedUser)]
public sealed class RecommendationController : ControllerBase
{
    private readonly IRecommendationService _recommendationService;

    public RecommendationController(IRecommendationService recommendationService) =>
        _recommendationService = recommendationService;

    [HttpGet]
    public async Task<IActionResult> GetRecommendations(CancellationToken ct)
    {
        var items = await _recommendationService.GetRecommendationsForUserAsync(this.GetCurrentUserId(), ct);
        return Ok(ApiResponse<IReadOnlyList<FoodDto>>.Ok("Gợi ý món ăn thành công", items));
    }

    [HttpGet("preferences")]
    public async Task<IActionResult> GetTastePreference(CancellationToken ct)
    {
        var pref = await _recommendationService.GetTastePreferenceAsync(this.GetCurrentUserId(), ct);
        return Ok(ApiResponse<TastePreferenceDto>.Ok("Lấy hồ sơ khẩu vị thành công", pref));
    }

    [HttpPut("preferences")]
    public async Task<IActionResult> UpdateTastePreference(
        [FromBody] UpdateTastePreferenceRequest request,
        CancellationToken ct)
    {
        var updated = await _recommendationService.UpdateTastePreferenceAsync(this.GetCurrentUserId(), request, ct);
        return Ok(ApiResponse<TastePreferenceDto>.Ok("Cập nhật khẩu vị ăn uống thành công", updated));
    }
}
