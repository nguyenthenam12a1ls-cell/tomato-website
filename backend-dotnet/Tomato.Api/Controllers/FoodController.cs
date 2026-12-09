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
[Route("api/food")]
[EnableRateLimiting("generalLimiter")]
public sealed class FoodController : ControllerBase
{
    private readonly IFoodService _foodService;

    public FoodController(IFoodService foodService)
    {
        _foodService = foodService;
    }

    [HttpPost("add")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> AddFood([FromForm] AddFoodRequest request, IFormFile? image, CancellationToken ct)
    {
        var payload = image.ToUploadedPayload();
        if (payload is not null)
        {
            await using var _ = payload.Content;
            var created = await _foodService.CreateFoodAsync(request, payload, this.GetActorContext(), ct);
            return Ok(ApiResponse<FoodDto>.Ok("Thêm món ăn thành công", created));
        }

        var res = await _foodService.CreateFoodAsync(request, null, this.GetActorContext(), ct);
        return Ok(ApiResponse<FoodDto>.Ok("Thêm món ăn thành công", res));
    }

    [HttpGet("list")]
    public async Task<IActionResult> ListFood([FromQuery] FoodQueryRequest query, CancellationToken ct)
    {
        var result = await _foodService.GetFoodsAsync(query, ct);
        if (result.Pagination is not null)
        {
            var paginatedResponse = new PaginatedApiResponse<FoodDto>
            {
                Success = true,
                Message = "Lấy danh sách món ăn thành công",
                Data = result.Items,
                Pagination = result.Pagination
            };
            return Ok(paginatedResponse);
        }

        return Ok(ApiResponse<IReadOnlyList<FoodDto>>.Ok("Lấy danh sách món ăn thành công", result.Items));
    }

    [HttpGet("suggestions")]
    public async Task<IActionResult> GetSuggestions([FromQuery] string? q, [FromQuery] int? limit, CancellationToken ct)
    {
        var result = await _foodService.GetSearchSuggestionsAsync(q, limit ?? 8, ct);
        return Ok(ApiResponse<SearchSuggestionsDto>.Ok("Lấy gợi ý tìm kiếm thành công", result));
    }

    [HttpPost("remove")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> RemoveFood([FromBody] RemoveFoodRequest request, CancellationToken ct)
    {
        var deleted = await _foodService.DeleteFoodAsync(request.Id, this.GetActorContext(), ct);
        return Ok(ApiResponse<FoodDto>.Ok("Đã xóa món ăn thành công", deleted));
    }

    [HttpGet("get/{foodId}")]
    public async Task<IActionResult> GetFoodById(string foodId, CancellationToken ct)
    {
        var parsedId = int.TryParse(foodId, out var num) ? num : -1;
        var food = await _foodService.GetFoodByIdAsync(parsedId, ct);
        return Ok(ApiResponse<FoodDto>.Ok("Lấy thông tin món ăn thành công", food));
    }

    [HttpPost("update")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UpdateFood([FromForm] UpdateFoodRequest request, IFormFile? image, CancellationToken ct)
    {
        var payload = image.ToUploadedPayload();
        if (payload is not null)
        {
            await using var _ = payload.Content;
            await _foodService.UpdateFoodAsync(request, payload, this.GetActorContext(), ct);
        }
        else
        {
            await _foodService.UpdateFoodAsync(request, null, this.GetActorContext(), ct);
        }

        return Ok(ApiResponse<object>.Ok("Cập nhật món ăn thành công"));
    }
}
