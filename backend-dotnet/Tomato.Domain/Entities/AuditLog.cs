namespace Tomato.Domain.Entities;

public class AuditLog
{
    public int Id { get; set; }
    public int? ActorId { get; set; }
    public string ActorRole { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Entity { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string Metadata { get; set; } = "{}";
    public DateTime CreatedAt { get; set; }

    public User? Actor { get; set; }
}
