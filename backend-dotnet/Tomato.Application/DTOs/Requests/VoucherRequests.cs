namespace Tomato.Application.DTOs.Requests;

public sealed class ApplyVoucherRequest
{
    public string Code { get; set; } = string.Empty;
    public double OrderAmount { get; set; }
}

public sealed class CreateVoucherRequest
{
    public string Code { get; set; } = string.Empty;
    public double? Discount { get; set; }
    public string? DiscountType { get; set; }
    public double? MinOrder { get; set; }
    public int? MaxUses { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

public sealed class UpdateVoucherRequest
{
    public string? Code { get; set; }
    public double? Discount { get; set; }
    public string? DiscountType { get; set; }
    public double? MinOrder { get; set; }
    public int? MaxUses { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool? IsActive { get; set; }
}
