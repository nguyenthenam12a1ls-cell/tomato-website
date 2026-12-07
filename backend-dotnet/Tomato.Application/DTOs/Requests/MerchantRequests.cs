namespace Tomato.Application.DTOs.Requests;

public sealed class UpdateMerchantRestaurantRequest
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Address { get; set; }
    public string? Province { get; set; }
    public string? District { get; set; }
    public string? Hours { get; set; }
    public string? DeliveryTime { get; set; }
    public string? DeliveryFee { get; set; }
    public string? CategoryMapping { get; set; }
    public string? Tags { get; set; }
    public bool? IsOpen { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}

public sealed class UpdateMerchantInventoryRequest
{
    public int? StockQuantity { get; set; }
    public bool? IsAvailable { get; set; }
}

public sealed class MerchantOrdersQueryRequest
{
    public string? Status { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int Limit { get; set; } = 20;
}

public sealed class UpdateMerchantOrderStatusRequest
{
    public string Status { get; set; } = string.Empty;
}

public sealed class MerchantReviewsQueryRequest
{
    public int Page { get; set; } = 1;
    public int Limit { get; set; } = 15;
}
