using System.Text.Json.Serialization;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.Interfaces.ExternalServices;

namespace Tomato.Application.DTOs.Responses;

public sealed record SupportTicketDto(
    int Id,
    string Type,
    int? UserId,
    string Name,
    string Email,
    int? OrderId,
    int? RestaurantId,
    int? ReviewId,
    string Subject,
    string Description,
    string Status,
    string ResolutionNote,
    int? ResolvedById,
    DateTime? ResolvedAt,
    DateTime CreatedAt,
    DateTime UpdatedAt);
