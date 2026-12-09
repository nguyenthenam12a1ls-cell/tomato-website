using System.Text.Json.Serialization;
using Tomato.Application.DTOs.Requests;

namespace Tomato.Application.DTOs.Responses;

public sealed record CartDetailedItemDto(
    int FoodId,
    string OptionHash,
    string OptionsSummary,
    string OptionsJson,
    int Quantity,
    double FinalUnitPrice);

public sealed class CartResponse
{
    public bool Success { get; init; } = true;
    public string Message { get; init; } = string.Empty;
    public IReadOnlyDictionary<string, int> Data { get; init; } = new Dictionary<string, int>();
    public IReadOnlyDictionary<string, int> CartData { get; init; } = new Dictionary<string, int>();
    public IReadOnlyList<CartDetailedItemDto> Items { get; init; } = [];
}

public sealed record OrderItemDto(
    int Id,
    int OrderId,
    int? FoodId,
    string FoodName,
    double FoodPrice,
    int Quantity,
    DateTime CreatedAt,
    string Name,
    double Price,
    double BasePrice = 0,
    string OptionsSummary = "",
    string OptionsJson = "{}");

public sealed record OrderDto(
    int Id,
    int UserId,
    int? RestaurantId,
    double Amount,
    double Subtotal,
    double DeliveryFee,
    double VatAmount,
    double DiscountAmount,
    string VoucherCode,
    string Status,
    bool Payment,
    string PaymentStatus,
    string PaymentMethod,
    string? PaymentTransactionId,
    string? IdempotencyKey,
    double? OriginalAmount,
    string Currency,
    string Note,
    DateTime? CancelledAt,
    string CancelReason,
    string RefundReason,
    double? RefundedAmount,
    DateTime? RefundedAt,
    string FirstName,
    string LastName,
    string Email,
    string Street,
    string City,
    string State,
    string Zipcode,
    string Country,
    string Phone,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    OrderAddressDto Address,
    IReadOnlyList<OrderItemDto> Items);

public sealed record PlaceOrderPaymentPayload(
    [property: JsonPropertyName("session_url"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? SessionUrl = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    double? Amount = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Currency = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    int? OrderId = null);

public sealed record PlaceOrderOutcome(
    string Message,
    PlaceOrderPaymentPayload Payload,
    bool Deduplicated = false);

public sealed record OrderStatsDto(int TotalOrders, double TotalRevenue, int TotalUsers);

public sealed record MonthlyRevenuePointDto(string Month, double Revenue);

public sealed record ChartDatasetDto(
    string Label,
    IReadOnlyList<double> Data,
    string BackgroundColor,
    string BorderColor,
    int BorderWidth,
    double Tension);

public sealed record ChartDataDto(
    IReadOnlyList<string> Labels,
    IReadOnlyList<ChartDatasetDto> Datasets);

public sealed record YearlyRevenueResponseDto(ChartDataDto Data);

public sealed record VnpayIpnResultDto(
    [property: JsonPropertyName("RspCode")] string RspCode,
    [property: JsonPropertyName("Message")] string Message);
