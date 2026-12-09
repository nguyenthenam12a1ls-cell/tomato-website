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
[Route("api/review")]
[EnableRateLimiting("generalLimiter")]
public sealed class ReviewController : ControllerBase
{
    private readonly IReviewService _reviewService;

    public ReviewController(IReviewService reviewService)
    {
        _reviewService = reviewService;
    }

    [HttpPost("add")]
    [Authorize(Policy = AuthPolicies.AuthenticatedUser)]
    public async Task<IActionResult> AddReview([FromBody] AddReviewRequest request, CancellationToken ct)
    {
        var review = await _reviewService.AddReviewAsync(this.GetCurrentUserId(), request, ct);
        return Ok(ApiResponse<ReviewDto>.Ok("Thêm đánh giá thành công", review));
    }

    [HttpGet("food/{foodId}")]
    public async Task<IActionResult> GetReviewsByFood(string foodId, CancellationToken ct)
    {
        var parsedId = int.TryParse(foodId, out var num) ? num : -1;
        var reviews = await _reviewService.GetReviewsByFoodAsync(parsedId, ct);
        return Ok(ApiResponse<IReadOnlyList<ReviewDto>>.Ok("Lấy danh sách đánh giá thành công", reviews));
    }
}
