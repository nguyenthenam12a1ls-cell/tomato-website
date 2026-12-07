using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface IChatService
{
    Task<ChatAskResponseDto> AskQuestionAsync(string? question, CancellationToken ct = default);
}
