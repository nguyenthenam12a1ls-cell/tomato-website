using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Tomato.Application.Interfaces.ExternalServices;
using Tomato.Domain.Constants;
using Tomato.Domain.Exceptions;

namespace Tomato.Infrastructure.APIClients.Payment;

public sealed class CodPaymentClient : IPaymentClient
{
    public string MethodName { get { return PaymentMethods.Cod; } }

    public Task<PaymentInitiationResult> InitiatePaymentAsync(PaymentInitiationRequest request, CancellationToken ct = default)
    {
        var paymentInitiationResult = new PaymentInitiationResult(
            true,
            PaymentMethods.Cod,
            null,
            null,
            null,
            "Đặt hàng thành công với phương thức thanh toán khi nhận hàng (COD).");
        return Task.FromResult(paymentInitiationResult);
    }

    public Task<bool> VerifySessionPaidAsync(string sessionId, CancellationToken ct = default)
    {
        return Task.FromResult(false);
    }

    public Task<string?> TryGetReusableCheckoutUrlAsync(string sessionId, CancellationToken ct = default)
    {
        return Task.FromResult<string?>(null);
    }

    public Task<PaymentRefundResult> RefundAsync(string sessionId, double? amountUsd = null, CancellationToken ct = default)
    {
        throw new BusinessRuleException("Đơn COD không hỗ trợ hoàn tiền qua Stripe");
    }
}
