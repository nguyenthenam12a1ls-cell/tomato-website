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
[Route("api/categories")]
[EnableRateLimiting("generalLimiter")]
public sealed class CategoryController : ControllerBase
{
    private readonly ICategoryService _categoryService;

    public CategoryController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    [HttpGet]
    public async Task<IActionResult> ListCategories([FromQuery] string? activeOnly, CancellationToken ct)
    {
        var onlyActive = string.Equals(activeOnly, "true", StringComparison.OrdinalIgnoreCase);
        var categories = await _categoryService.ListCategoriesAsync(onlyActive, ct);
        return Ok(ApiResponse<IReadOnlyList<CategoryDto>>.Ok("Lấy danh sách danh mục thành công", categories));
    }

    [HttpPost("seed")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> SeedCategories(CancellationToken ct)
    {
        var categories = await _categoryService.SeedDefaultsAsync(this.GetActorContext(), ct);
        return Ok(ApiResponse<IReadOnlyList<CategoryDto>>.Ok("Khởi tạo danh mục mặc định thành công", categories));
    }

    [HttpPost]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> CreateCategory([FromBody] CreateCategoryRequest request, CancellationToken ct)
    {
        var created = await _categoryService.CreateCategoryAsync(request, this.GetActorContext(), ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<CategoryDto>.Ok("Tạo danh mục thành công", created));
    }

    [HttpPut("{id}")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> UpdateCategory(string id, [FromBody] UpdateCategoryRequest request, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        var updated = await _categoryService.UpdateCategoryAsync(parsedId, request, this.GetActorContext(), ct);
        return Ok(ApiResponse<CategoryDto>.Ok("Cập nhật danh mục thành công", updated));
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> DeleteCategory(string id, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        await _categoryService.DeleteCategoryAsync(parsedId, this.GetActorContext(), ct);
        return Ok(ApiResponse<object>.Ok("Xóa danh mục thành công"));
    }
}
