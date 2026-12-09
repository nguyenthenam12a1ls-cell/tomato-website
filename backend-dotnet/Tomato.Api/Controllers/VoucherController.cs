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
[Route("api/voucher")]
[EnableRateLimiting("generalLimiter")]
public sealed class VoucherController : ControllerBase
{
    private readonly IVoucherService _voucherService;

    public VoucherController(IVoucherService voucherService)
    {
        _voucherService = voucherService;
    }

    [HttpPost("apply")]
    [Authorize(Policy = AuthPolicies.AuthenticatedUser)]
    public async Task<IActionResult> ApplyVoucher([FromBody] ApplyVoucherRequest request, CancellationToken ct)
    {
        var result = await _voucherService.ApplyVoucherAsync(request.Code, request.OrderAmount, ct);
        return Ok(ApiResponse<ApplyVoucherResponseDto>.Ok(result.Message, result));
    }

    [HttpGet("list")]
    public async Task<IActionResult> ListVouchers(CancellationToken ct)
    {
        var vouchers = await _voucherService.ListActiveVouchersAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<VoucherDto>>.Ok("Lấy danh sách voucher thành công", vouchers));
    }

    [HttpGet("admin/list")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> ListAdminVouchers(CancellationToken ct)
    {
        var vouchers = await _voucherService.ListAllForAdminAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<VoucherDto>>.Ok("Lấy toàn bộ danh sách voucher thành công", vouchers));
    }

    [HttpPost("add")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> AddVoucher([FromBody] CreateVoucherRequest request, CancellationToken ct)
    {
        var created = await _voucherService.CreateVoucherAsync(request, this.GetActorContext(), ct);
        return Ok(ApiResponse<VoucherDto>.Ok("Thêm voucher thành công", created));
    }

    [HttpPut("{id}")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> UpdateVoucher(string id, [FromBody] UpdateVoucherRequest request, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        var updated = await _voucherService.UpdateVoucherAsync(parsedId, request, this.GetActorContext(), ct);
        return Ok(ApiResponse<VoucherDto>.Ok("Cập nhật voucher thành công", updated));
    }

    [HttpPatch("{id}/toggle")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> ToggleVoucher(string id, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        var updated = await _voucherService.ToggleVoucherStatusAsync(parsedId, this.GetActorContext(), ct);
        return Ok(ApiResponse<VoucherDto>.Ok("Cập nhật trạng thái voucher thành công", updated));
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> DeleteVoucher(string id, CancellationToken ct)
    {
        var parsedId = int.TryParse(id, out var num) ? num : -1;
        await _voucherService.DeleteVoucherAsync(parsedId, this.GetActorContext(), ct);
        return Ok(ApiResponse<object>.Ok("Xóa voucher thành công"));
    }
}
