using Tomato.Domain.Constants;

namespace Tomato.Domain.Entities;

public class Restaurant
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Province { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string Image { get; set; } = string.Empty;
    public string Logo { get; set; } = string.Empty;
    public double Rating { get; set; }
    public string DeliveryTime { get; set; } = "30-45'";
    public string DeliveryFee { get; set; } = "15k ship";
    public string Hours { get; set; } = "08:00-22:00";
    public string CategoryMapping { get; set; } = string.Empty;
    public string Tags { get; set; } = "[]";
    public bool IsOpen { get; set; } = true;
    public double CommissionRate { get; set; } = 15.0;
    public string ApprovalStatus { get; set; } = "approved";
    public DateTime? ApprovedAt { get; set; }
    public string RejectionReason { get; set; } = string.Empty;
    public string BusinessLicense { get; set; } = string.Empty;
    public int? OwnerId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public User? Owner { get; set; }
    public ICollection<Food> Foods { get; set; } = [];
    public ICollection<Order> Orders { get; set; } = [];
}
