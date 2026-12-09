using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Services.Interfaces;

namespace Tomato.Api.Controllers;

[ApiController]
[Route("api/chat")]
[EnableRateLimiting("generalLimiter")]
public sealed class ChatController : ControllerBase
{
    private readonly IChatService _chatService;

    public ChatController(IChatService chatService)
    {
        _chatService = chatService;
    }

    [HttpPost("ask")]
    public async Task<IActionResult> AskChatbot([FromBody] ChatAskRequest? request, CancellationToken ct)
    {
        var question = !string.IsNullOrWhiteSpace(request?.Message) ? request!.Message : request?.Question;
        var result = await _chatService.AskQuestionAsync(question, ct);
        return Ok(ApiResponse<ChatAskResponseDto>.Ok("Phản hồi thành công", result));
    }
}
