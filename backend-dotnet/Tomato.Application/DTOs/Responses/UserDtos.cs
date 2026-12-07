using System.Text.Json.Serialization;

namespace Tomato.Application.DTOs.Responses;

public sealed record AdminDataDto(int Id, string Name, string Email, string Role);

public sealed record UserProfileDto(
    int Id,
    string Name,
    string Email,
    string Role,
    string Status,
    string Avatar,
    string Phone,
    string Street,
    string Ward,
    string Province,
    string Country,
    string Dob,
    string Gender,
    string Bio);
