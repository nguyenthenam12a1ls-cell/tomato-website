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
[Route("api/cart")]
[EnableRateLimiting("generalLimiter")]
[Authorize(Policy = AuthPolicies.AuthenticatedUser)]
public sealed class CartController : ControllerBase
{
    private readonly ICartService _cartService;

    public CartController(ICartService cartService) => _cartService = cartService;

    [HttpPost("add")]
    public async Task<IActionResult> AddToCart([FromBody] CartItemMutationRequest request, CancellationToken ct)
    {
        await _cartService.AddToCartAsync(this.GetCurrentUserId(), request.ItemId, ct);
        return Ok(ApiResponse<object>.Ok("Đã thêm vào giỏ hàng"));
    }

    [HttpPost("remove")]
    public async Task<IActionResult> RemoveFromCart([FromBody] CartItemMutationRequest request, CancellationToken ct)
    {
        await _cartService.RemoveFromCartAsync(this.GetCurrentUserId(), request.ItemId, ct);
        return Ok(ApiResponse<object>.Ok("Đã xóa món ăn khỏi giỏ hàng"));
    }

    [HttpPost("get")]
    public async Task<IActionResult> GetCart(CancellationToken ct)
    {
        var cartData = await _cartService.GetCartAsync(this.GetCurrentUserId(), ct);
        return Ok(new CartResponse
        {
            Success = true,
            Message = "Thao tác giỏ hàng thành công",
            Data = cartData,
            CartData = cartData
        });
    }
}
