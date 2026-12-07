using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Tomato.Api.Authorization;
using Tomato.Api.Extensions;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Constants;

namespace Tomato.Api.Controllers;

[ApiController]
[Route("api/flashsale")]
[EnableRateLimiting("generalLimiter")]
public sealed class FlashSaleController : ControllerBase
{
    private readonly IFlashSaleService _flashSaleService;

    public FlashSaleController(IFlashSaleService flashSaleService)
    {
        _flashSaleService = flashSaleService;
    }

    [HttpGet("list")]
    public async Task<IActionResult> GetActiveFlashSales(CancellationToken ct)
    {
        var flashSales = await _flashSaleService.GetActiveFlashSalesAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<FlashSaleDto>>.Ok("Lấy danh sách Flash Sale thành công", flashSales));
    }

    [HttpPost("add")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> AddFlashSale([FromBody] CreateFlashSaleRequest request, CancellationToken ct)
    {
        var created = await _flashSaleService.CreateFlashSaleAsync(request, this.GetActorContext(), ct);
        return Ok(ApiResponse<FlashSaleDto>.Ok("Tạo Flash Sale thành công!", created));
    }

    [HttpPost("rotate")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> RotateFlashSales(CancellationToken ct)
    {
        var result = await _flashSaleService.RotateRandomFlashSalesAsync(
            FlashSaleDefaults.BatchSize,
            FlashSaleDefaults.DurationHours,
            this.GetActorContext(),
            ct);
        return Ok(ApiResponse<IReadOnlyList<FlashSaleDto>>.Ok(
            "Đã xoay vòng 8 món Flash Sale ngẫu nhiên trong 8 giờ tới!",
            result.FlashSales));
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> DeleteFlashSale(string id, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        await _flashSaleService.DeleteFlashSaleAsync(parsedId, this.GetActorContext(), ct);
        return Ok(ApiResponse<object>.Ok("Xóa Flash Sale thành công!"));
    }
}
