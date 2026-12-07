using System.Text.Json;

namespace Tomato.Application.DTOs.Requests;

public sealed class UpsertCmsPageRequest
{
    public string? Title { get; set; }
    public string? Slug { get; set; }
    public string? Summary { get; set; }
    public string? Content { get; set; }
    public string? Status { get; set; }
    public DateTime? PublishedAt { get; set; }
    public string? SeoTitle { get; set; }
    public string? SeoDescription { get; set; }
}

public sealed class UpsertHomeSectionRequest
{
    public string? Title { get; set; }
    public string? Subtitle { get; set; }
    public JsonElement? Config { get; set; }
    public string? ConfigJson { get; set; }
    public bool? IsVisible { get; set; }
    public int? OrderIndex { get; set; }
}

public sealed class ReorderSectionItemRequest
{
    public int Id { get; set; }
    public int OrderIndex { get; set; }
}

public sealed class ReorderHomeSectionsRequest
{
    public List<ReorderSectionItemRequest> Items { get; set; } = [];
}

public sealed class UpsertFaqRequest
{
    public string? Question { get; set; }
    public string? Answer { get; set; }
    public string? Category { get; set; }
    public int? OrderIndex { get; set; }
    public string? Status { get; set; }
    public DateTime? PublishedAt { get; set; }
}
