using System.Text.Json;

namespace Tomato.Application.DTOs.Requests;

public sealed class UpsertCampaignRequest
{
    public string? Name { get; set; }
    public string? Slug { get; set; }
    public string? Description { get; set; }
    public string? Status { get; set; }
    public DateTime? StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public int? BannerId { get; set; }
}
