namespace Tomato.Domain.Entities;

public class SupportTicket
{
    public int Id { get; set; }
    public string Type { get; set; } = "complaint";
    public int? UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int? OrderId { get; set; }
    public int? RestaurantId { get; set; }
    public int? ReviewId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "open";
    public string ResolutionNote { get; set; } = string.Empty;
    public int? ResolvedById { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
