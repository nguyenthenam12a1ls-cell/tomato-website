namespace Tomato.Application.Interfaces.ExternalServices;

public sealed record PaymentInitiationRequest(
    int OrderId,
    double AmountUsd,
    double FinalAmount,
    double DeliveryFeeUsd,
    double VatAmountUsd,
    double DiscountAmountUsd,
    string Currency,
    string FrontendUrl,
    string ApiBaseUrl,
    string ClientIp,
    string? VoucherCode,
    IReadOnlyList<PaymentLineItemDto> Items);

public sealed record PaymentLineItemDto(string Name, double UnitPriceUsd, int Quantity);

public sealed record PaymentInitiationResult(
    bool Success,
    string Method,
    string? PaymentUrl,
    string? SessionId,
    double? AmountVnd,
    string? Message);

public sealed record PaymentRefundResult(string RefundId, string Status, double? AmountUsd);

public sealed record StripeWebhookEventData(
    string EventType,
    int? OrderId,
    string? SessionId,
    bool IsPaid);

public interface IPaymentClient
{
    string MethodName { get; }
    Task<PaymentInitiationResult> InitiatePaymentAsync(PaymentInitiationRequest request, CancellationToken ct = default);
    Task<bool> VerifySessionPaidAsync(string sessionId, CancellationToken ct = default);
    Task<string?> TryGetReusableCheckoutUrlAsync(string sessionId, CancellationToken ct = default);
    Task<PaymentRefundResult> RefundAsync(string sessionId, double? amountUsd = null, CancellationToken ct = default);
}
