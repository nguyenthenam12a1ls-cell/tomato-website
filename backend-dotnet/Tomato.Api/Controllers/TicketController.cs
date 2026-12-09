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
[Route("api/tickets")]
[EnableRateLimiting("generalLimiter")]
public sealed class TicketController : ControllerBase
{
    private readonly ITicketService _ticketService;

    public TicketController(ITicketService ticketService)
    {
        _ticketService = ticketService;
    }

    [HttpPost("contact")]
    public async Task<IActionResult> CreatePublicContact([FromBody] CreatePublicContactRequest request, CancellationToken ct)
    {
        var created = await _ticketService.CreatePublicContactAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<SupportTicketDto>.Ok("Đã gửi tin nhắn liên hệ thành công!", created));
    }

    [HttpPost]
    [Authorize(Policy = AuthPolicies.AuthenticatedUser)]
    public async Task<IActionResult> CreateCustomerTicket([FromBody] CreateCustomerTicketRequest request, CancellationToken ct)
    {
        var created = await _ticketService.CreateCustomerTicketAsync(this.GetCurrentUserId(), request, ct);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<SupportTicketDto>.Ok("Đã gửi khiếu nại / báo cáo thành công!", created));
    }

    [HttpGet("my")]
    [Authorize(Policy = AuthPolicies.AuthenticatedUser)]
    public async Task<IActionResult> ListMyTickets(CancellationToken ct)
    {
        var list = await _ticketService.ListMyTicketsAsync(this.GetCurrentUserId(), ct);
        return Ok(ApiResponse<IReadOnlyList<SupportTicketDto>>.Ok("Lấy danh sách yêu cầu hỗ trợ thành công", list));
    }
}
