namespace Tomato.Application.Interfaces.ExternalServices;

public interface IAiChatClient
{
    Task<string?> AskAsync(string prompt, CancellationToken ct = default);
}
