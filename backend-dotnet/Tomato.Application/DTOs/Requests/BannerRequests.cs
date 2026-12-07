using System.Text.Json;

namespace Tomato.Application.DTOs.Requests;

public sealed class CreateBannerRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public string? CtaText { get; set; }
    public string? Image { get; set; }
    public string? Link { get; set; }
    public string? Position { get; set; }
    public string? Status { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool? IsActive { get; set; }
    public int? OrderIndex { get; set; }
}

public sealed class UpdateBannerRequest
{
    public string? Title { get; set; }
    public string? Subtitle { get; set; }
    public string? CtaText { get; set; }
    public string? Link { get; set; }
    public string? Position { get; set; }
    public string? Status { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool? IsActive { get; set; }
    public int? OrderIndex { get; set; }
}
