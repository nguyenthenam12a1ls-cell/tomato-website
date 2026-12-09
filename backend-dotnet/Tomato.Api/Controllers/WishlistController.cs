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
[Route("api/wishlist")]
[EnableRateLimiting("generalLimiter")]
[Authorize(Policy = AuthPolicies.AuthenticatedUser)]
public sealed class WishlistController : ControllerBase
{
    private readonly IWishlistService _wishlistService;

    public WishlistController(IWishlistService wishlistService)
    {
        _wishlistService = wishlistService;
    }

    [HttpPost("toggle")]
    public async Task<IActionResult> ToggleWishlist([FromBody] ToggleWishlistRequest request, CancellationToken ct)
    {
        var result = await _wishlistService.ToggleWishlistAsync(this.GetCurrentUserId(), request.FoodId, ct);
        return Ok(ApiResponse<object>.Ok(result.Message));
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyWishlist(CancellationToken ct)
    {
        var items = await _wishlistService.GetMyWishlistAsync(this.GetCurrentUserId(), ct);
        return Ok(ApiResponse<IReadOnlyList<WishlistItemDto>>.Ok("Lấy danh sách yêu thích thành công", items));
    }
}
