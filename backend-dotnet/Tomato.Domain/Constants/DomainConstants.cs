namespace Tomato.Domain.Constants;

public static class UserRoles
{
    public const string User = "user";
    public const string Admin = "admin";
    public const string Merchant = "merchant";
}

public static class UserStatuses
{
    public const string Active = "active";
    public const string Blocked = "blocked";
}

public static class OrderStatuses
{
    public const string Processing = "Food Processing";
    public const string OutForDelivery = "Out for delivery";
    public const string Delivered = "Delivered";
    public const string Cancelled = "Cancelled";
}

public static class PaymentStatuses
{
    public const string Pending = "pending";
    public const string Paid = "paid";
    public const string Failed = "failed";
    public const string Refunded = "refunded";
}

public static class PaymentMethods
{
    public const string Cod = "cod";
    public const string Stripe = "stripe";
    public const string VnPay = "vnpay";
}

public static class CacheKeys
{
    public const string FoodsAll = "foods:all";
    public const string RestaurantsAll = "restaurants:all";
    public static string FoodDetail(int id)
    {
        return $"food:{id}";
    }
}

public static class ApprovalStatuses
{
    public const string Pending = "pending";
    public const string Approved = "approved";
    public const string Rejected = "rejected";
}

public static class FlashSaleDefaults
{
    public const int DurationHours = 8;
    public const int BatchSize = 8;
    public static readonly int[] DiscountPool = [15, 20, 25, 30, 35];
}
