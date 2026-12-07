using System.Text.Json.Serialization;

namespace Tomato.Application.DTOs.Responses;

public sealed record CategoryDto(
    int Id,
    string Name,
    string Slug,
    string Description,
    string Image,
    bool IsActive,
    int OrderIndex,
    DateTime CreatedAt,
    DateTime UpdatedAt);
