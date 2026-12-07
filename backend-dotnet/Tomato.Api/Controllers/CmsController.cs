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
[Route("api/cms")]
[EnableRateLimiting("generalLimiter")]
public sealed class CmsController : ControllerBase
{
    private readonly ICmsService _cmsService;

    public CmsController(ICmsService cmsService) => _cmsService = cmsService;

    [HttpGet("pages")]
    public async Task<IActionResult> GetPublicPages(CancellationToken ct)
    {
        var pages = await _cmsService.GetPublicPagesAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<CmsPageDto>>.Ok("Lấy danh sách trang CMS thành công", pages));
    }

    [HttpGet("pages/{slug}")]
    public async Task<IActionResult> GetPublicPageBySlug(string slug, CancellationToken ct)
    {
        var page = await _cmsService.GetPublicPageBySlugAsync(slug, ct);
        return Ok(ApiResponse<CmsPageDto>.Ok("Lấy nội dung trang thành công", page));
    }

    [HttpGet("sections")]
    public async Task<IActionResult> GetPublicSections(CancellationToken ct)
    {
        var sections = await _cmsService.GetPublicSectionsAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<HomeSectionDto>>.Ok("Lấy cấu hình section trang chủ thành công", sections));
    }

    [HttpGet("faqs")]
    public async Task<IActionResult> GetPublicFaqs(CancellationToken ct)
    {
        var faqs = await _cmsService.GetPublicFaqsAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<FaqItemDto>>.Ok("Lấy danh sách FAQ thành công", faqs));
    }

    [HttpPost("admin/seed")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> SeedCmsDefaults(CancellationToken ct)
    {
        var result = await _cmsService.SeedDefaultsAsync(this.GetActorContext(), ct);
        return Ok(ApiResponse<CmsSeedResultDto>.Ok("Khởi tạo dữ liệu CMS mặc định thành công", result));
    }

    [HttpGet("admin/pages")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> ListAdminPages(CancellationToken ct)
    {
        var pages = await _cmsService.ListAdminPagesAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<CmsPageDto>>.Ok("Lấy danh sách trang CMS quản trị thành công", pages));
    }

    [HttpPost("admin/pages")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> CreateAdminPage([FromBody] UpsertCmsPageRequest request, CancellationToken ct)
    {
        var created = await _cmsService.CreatePageAsync(request, this.GetActorContext(), ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<CmsPageDto>.Ok("Tạo trang nội dung thành công", created));
    }

    [HttpPut("admin/pages/{id}")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> UpdateAdminPage(string id, [FromBody] UpsertCmsPageRequest request, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        var updated = await _cmsService.UpdatePageAsync(parsedId, request, this.GetActorContext(), ct);
        return Ok(ApiResponse<CmsPageDto>.Ok("Cập nhật trang nội dung thành công", updated));
    }

    [HttpDelete("admin/pages/{id}")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> DeleteAdminPage(string id, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        await _cmsService.DeletePageAsync(parsedId, this.GetActorContext(), ct);
        return Ok(ApiResponse<object>.Ok("Xóa trang nội dung thành công"));
    }

    [HttpGet("admin/sections")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> ListAdminSections(CancellationToken ct)
    {
        var sections = await _cmsService.ListAdminSectionsAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<HomeSectionDto>>.Ok("Lấy danh sách section quản trị thành công", sections));
    }

    [HttpPut("admin/sections/reorder")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> ReorderAdminSections([FromBody] ReorderHomeSectionsRequest request, CancellationToken ct)
    {
        var list = await _cmsService.ReorderSectionsAsync(request.Items, this.GetActorContext(), ct);
        return Ok(ApiResponse<IReadOnlyList<HomeSectionDto>>.Ok("Sắp xếp thứ tự section thành công", list));
    }

    [HttpPut("admin/sections/{sectionKey}")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> UpsertAdminSection(
        string sectionKey,
        [FromBody] UpsertHomeSectionRequest request,
        CancellationToken ct)
    {
        var saved = await _cmsService.UpsertSectionAsync(sectionKey, request, this.GetActorContext(), ct);
        return Ok(ApiResponse<HomeSectionDto>.Ok("Cập nhật section trang chủ thành công", saved));
    }

    [HttpGet("admin/faqs")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> ListAdminFaqs(CancellationToken ct)
    {
        var faqs = await _cmsService.ListAdminFaqsAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<FaqItemDto>>.Ok("Lấy danh sách FAQ quản trị thành công", faqs));
    }

    [HttpPost("admin/faqs")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> CreateAdminFaq([FromBody] UpsertFaqRequest request, CancellationToken ct)
    {
        var created = await _cmsService.CreateFaqAsync(request, this.GetActorContext(), ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<FaqItemDto>.Ok("Tạo FAQ thành công", created));
    }

    [HttpPut("admin/faqs/{id}")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> UpdateAdminFaq(string id, [FromBody] UpsertFaqRequest request, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        var updated = await _cmsService.UpdateFaqAsync(parsedId, request, this.GetActorContext(), ct);
        return Ok(ApiResponse<FaqItemDto>.Ok("Cập nhật FAQ thành công", updated));
    }

    [HttpDelete("admin/faqs/{id}")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> DeleteAdminFaq(string id, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        await _cmsService.DeleteFaqAsync(parsedId, this.GetActorContext(), ct);
        return Ok(ApiResponse<object>.Ok("Xóa FAQ thành công"));
    }
}
