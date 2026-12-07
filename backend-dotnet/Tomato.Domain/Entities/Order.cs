using Tomato.Domain.Constants;

namespace Tomato.Domain.Entities;

public class Order
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int? RestaurantId { get; set; }
    public double Amount { get; set; }
    public double Subtotal { get; set; }
    public double DeliveryFee { get; set; }
    public double VatAmount { get; set; }
    public double DiscountAmount { get; set; }
    public string VoucherCode { get; set; } = string.Empty;
    public string Status { get; set; } = OrderStatuses.Processing;
    public bool Payment { get; set; }
    public string PaymentStatus { get; set; } = PaymentStatuses.Pending;
    public string PaymentMethod { get; set; } = PaymentMethods.Cod;
    public string? PaymentTransactionId { get; set; }
    public string? IdempotencyKey { get; set; }
    public double? OriginalAmount { get; set; }
    public string Currency { get; set; } = "usd";
    public string Note { get; set; } = string.Empty;
    public DateTime? CancelledAt { get; set; }
    public string CancelReason { get; set; } = string.Empty;
    public string RefundReason { get; set; } = string.Empty;
    public double? RefundedAmount { get; set; }
    public DateTime? RefundedAt { get; set; }

    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Street { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Zipcode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public User User { get; set; } = null!;
    public Restaurant? Restaurant { get; set; }
    public ICollection<OrderItem> Items { get; set; } = [];
}
