using System.Text.Json;

namespace Tomato.Application.DTOs.Requests;

public sealed class AdminTicketsQueryRequest
{
    public int Page { get; set; } = 1;
    public int Limit { get; set; } = 15;
    public string? Status { get; set; }
    public string? Type { get; set; }
    public string? Search { get; set; }
}

public sealed class ResolveTicketRequest
{
    public string? Status { get; set; }
    public string? ResolutionNote { get; set; }
}

public sealed class CreatePublicContactRequest
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public sealed class CreateCustomerTicketRequest
{
    public string? Type { get; set; }
    public string? Name { get; set; }
    public string? Email { get; set; }
    public int? OrderId { get; set; }
    public int? RestaurantId { get; set; }
    public int? ReviewId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}
