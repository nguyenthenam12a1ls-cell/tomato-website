using System.Text.Json.Serialization;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.Interfaces.ExternalServices;

namespace Tomato.Application.DTOs.Responses;

public sealed record CampaignDto(
    int Id,
    string Name,
    string Slug,
    string Description,
    string Status,
    DateTime? StartsAt,
    DateTime? EndsAt,
    int? BannerId,
    DateTime CreatedAt,
    DateTime UpdatedAt);
