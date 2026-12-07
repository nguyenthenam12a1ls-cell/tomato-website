using System.Text.Json.Serialization;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.Interfaces.ExternalServices;

namespace Tomato.Application.DTOs.Responses;

public sealed record MediaFileItemDto(
    string Filename,
    long SizeBytes,
    DateTime UpdatedAt,
    IReadOnlyList<string> UsedBy,
    bool IsUnused);

public sealed record MediaUploadResultDto(string Filename, long SizeBytes);

public sealed record MediaDeleteResultDto(string Filename);
