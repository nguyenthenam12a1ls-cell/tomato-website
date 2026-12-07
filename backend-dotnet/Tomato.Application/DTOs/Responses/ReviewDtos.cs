using System.Text.Json.Serialization;
using Tomato.Application.DTOs.Requests;

namespace Tomato.Application.DTOs.Responses;

public sealed record ReviewUserSummaryDto(string Name, string Avatar);

public sealed record ReviewDto(
    int Id,
    int Rating,
    string Comment,
    int UserId,
    int FoodId,
    DateTime CreatedAt,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    ReviewUserSummaryDto? User = null);
