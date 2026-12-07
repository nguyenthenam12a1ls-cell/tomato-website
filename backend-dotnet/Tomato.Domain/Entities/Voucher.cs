namespace Tomato.Domain.Entities;

public class Voucher
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public double Discount { get; set; }
    public string DiscountType { get; set; } = "percent";
    public double MinOrder { get; set; }
    public int MaxUses { get; set; } = 100;
    public int UsedCount { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public ICollection<VoucherUsage> Usages { get; set; } = [];
}
