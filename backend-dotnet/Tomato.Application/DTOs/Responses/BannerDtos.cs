using System.Text.Json.Serialization;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.Interfaces.ExternalServices;

namespace Tomato.Application.DTOs.Responses;

public sealed record BannerDto(
    int Id,
    string Title,
    string Subtitle,
    string CtaText,
    string Image,
    string Link,
    string Position,
    string Status,
    DateTime? PublishedAt,
    DateTime? ExpiresAt,
    bool IsActive,
    int OrderIndex,
    DateTime CreatedAt,
    DateTime UpdatedAt);
