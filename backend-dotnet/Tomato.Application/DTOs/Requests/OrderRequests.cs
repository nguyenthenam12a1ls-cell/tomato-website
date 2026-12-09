namespace Tomato.Application.DTOs.Requests;

public sealed class OrderAddressDto
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Street { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Zipcode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
}

public sealed class FoodCustomizationSelectionRequest
{
    public string? SizeCode { get; set; }
    public List<string> ToppingCodes { get; set; } = [];
    public string? SpiceLevel { get; set; }
    public string? SugarLevel { get; set; }
    public string? IceLevel { get; set; }
    public List<string> ExcludedIngredients { get; set; } = [];
}

public sealed class PlaceOrderItemRequest
{
    public int? Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public double Price { get; set; }
    public int Quantity { get; set; }
    public FoodCustomizationSelectionRequest? Customization { get; set; }
}

public sealed class PlaceOrderRequest
{
    public string PaymentMethod { get; set; } = string.Empty;
    public double Amount { get; set; }
    public OrderAddressDto Address { get; set; } = new();
    public List<PlaceOrderItemRequest> Items { get; set; } = [];
    public string? VoucherCode { get; set; }
    public string? Note { get; set; }
    public string? IdempotencyKey { get; set; }
}

public sealed class VerifyOrderRequest
{
    public int OrderId { get; set; }
    public object? Success { get; set; }
    public string? SessionId { get; set; }
}

public sealed class UserOrdersFilterRequest
{
    public string? Status { get; set; }
}

public sealed class UpdateOrderStatusRequest
{
    public int OrderId { get; set; }
    public string Status { get; set; } = string.Empty;
}

public sealed class CancelOrderRequest
{
    public string? CancelReason { get; set; }
}
