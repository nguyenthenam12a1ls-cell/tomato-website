using System.Text.Json;

namespace Tomato.Application.DTOs.Requests;

public sealed class ChatAskRequest
{
    public string? Message { get; set; }
    public string? Question { get; set; }
}
