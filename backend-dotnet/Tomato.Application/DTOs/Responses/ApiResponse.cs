using System.Text.Json.Serialization;

namespace Tomato.Application.DTOs.Responses;

public sealed class ApiResponse<T>
{
    public bool Success { get; init; } = true;
    public string Message { get; init; } = string.Empty;
    public T? Data { get; init; }

    public static ApiResponse<T> Ok(string message, T? data = default)
    {
        return new() { Success = true, Message = message, Data = data };
    }
}

public sealed class ApiErrorResponse
{
    public bool Success { get; init; } = false;
    public string Status { get; init; } = "error";
    public string Message { get; init; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Stack { get; init; }
}

public sealed class AuthTokenResponse
{
    public bool Success { get; init; } = true;
    public string Message { get; init; } = string.Empty;
    public string Data { get; init; } = string.Empty;
    public string Token { get; init; } = string.Empty;
}

public sealed class PaginationMeta
{
    public int Page { get; init; }
    public int Limit { get; init; }
    public int Total { get; init; }
    public int TotalPages { get; init; }
}

public sealed class PaginatedApiResponse<T>
{
    public bool Success { get; init; } = true;
    public string Message { get; init; } = string.Empty;
    public IReadOnlyList<T> Data { get; init; } = [];
    public PaginationMeta Pagination { get; init; } = new();
}
