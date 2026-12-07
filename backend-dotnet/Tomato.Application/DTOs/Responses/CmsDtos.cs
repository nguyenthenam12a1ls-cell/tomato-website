using System.Text.Json.Serialization;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.Interfaces.ExternalServices;

namespace Tomato.Application.DTOs.Responses;

public sealed record CmsPageDto(
    int Id,
    string Slug,
    string Title,
    string Summary,
    string Content,
    string Status,
    DateTime? PublishedAt,
    string SeoTitle,
    string SeoDescription,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record HomeSectionDto(
    int Id,
    string SectionKey,
    string Title,
    string Subtitle,
    string ConfigJson,
    object Config,
    bool IsVisible,
    int OrderIndex,
    DateTime UpdatedAt);

public sealed record FaqItemDto(
    int Id,
    string Question,
    string Answer,
    string Category,
    int OrderIndex,
    string Status,
    DateTime? PublishedAt,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record CmsSeedResultDto(int CreatedCount);
