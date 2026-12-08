namespace Tomato.Application.DTOs.Requests;

public sealed class NearbyRestaurantsQuery
{
    public double? Lat { get; set; }
    public double? Lng { get; set; }
    public string? Radius { get; set; }
    public string? Province { get; set; }
    public string? District { get; set; }
    public string? Collection { get; set; }
}

public sealed class ApplyPartnerRequest
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? Province { get; set; }
    public string? District { get; set; }
    public string? Hours { get; set; }
    public string? BusinessLicense { get; set; }
    public string? Tags { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}

public sealed class CreateRestaurantRequest
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? Province { get; set; }
    public string? District { get; set; }
    public string? DeliveryTime { get; set; }
    public string? DeliveryFee { get; set; }
    public string? Hours { get; set; }
    public string? CategoryMapping { get; set; }
    public string? Tags { get; set; }
    public double? Rating { get; set; }
    public double? CommissionRate { get; set; }
    public string? ApprovalStatus { get; set; }
    public bool? IsOpen { get; set; }
    public int? OwnerId { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}

public sealed class UpdateRestaurantRequest
{
    public int? Id { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Address { get; set; }
    public string? Province { get; set; }
    public string? District { get; set; }
    public string? DeliveryTime { get; set; }
    public string? DeliveryFee { get; set; }
    public string? Hours { get; set; }
    public string? CategoryMapping { get; set; }
    public string? Tags { get; set; }
    public double? Rating { get; set; }
    public double? CommissionRate { get; set; }
    public string? ApprovalStatus { get; set; }
    public bool? IsOpen { get; set; }
    public string? OwnerId { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}

public sealed class RemoveRestaurantRequest
{
    public int? Id { get; set; }
}
