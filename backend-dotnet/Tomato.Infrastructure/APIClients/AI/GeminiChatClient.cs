using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Tomato.Application.Interfaces.ExternalServices;

namespace Tomato.Infrastructure.APIClients.AI;

public sealed class GeminiChatClient : IAiChatClient, IDisposable
{
    private readonly IConfiguration _configuration;
    private readonly HttpClient _httpClient;

    public GeminiChatClient(IConfiguration configuration, HttpMessageHandler? testHandler = null)
    {
        _configuration = configuration;
        _httpClient = testHandler is not null
            ? new HttpClient(testHandler)
            : new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(10) })
            {
                Timeout = TimeSpan.FromSeconds(8)
            };
    }

    public async Task<string?> AskAsync(string prompt, CancellationToken ct = default)
    {
        var apiKey = _configuration["Gemini:ApiKey"] ?? _configuration["GEMINI_API_KEY"];
        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(prompt))
        {
            return null;
        }

        try
        {
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent?key={Uri.EscapeDataString(apiKey)}";
            var payload = new
            {
                contents = new[]
                {
                    new
                    {
                        role = "user",
                        parts = new[] { new { text = prompt } }
                    }
                }
            };

            using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            using var res = await _httpClient.PostAsync(url, content, ct);
            if (!res.IsSuccessStatusCode)
            {
                return null;
            }

            await using var stream = await res.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

            if (!doc.RootElement.TryGetProperty("candidates", out var candidates) ||
                candidates.ValueKind != JsonValueKind.Array ||
                candidates.GetArrayLength() == 0)
            {
                return null;
            }

            var firstCandidate = candidates[0];
            if (!firstCandidate.TryGetProperty("content", out var contentEl) ||
                !contentEl.TryGetProperty("parts", out var parts) ||
                parts.ValueKind != JsonValueKind.Array ||
                parts.GetArrayLength() == 0)
            {
                return null;
            }

            return parts[0].TryGetProperty("text", out var textEl) ? textEl.GetString() : null;
        }
        catch
        {
            return null;
        }
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}
