using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Tomato.Application.Interfaces.ExternalServices;
using Tomato.Domain.Constants;
using Tomato.Domain.Exceptions;

namespace Tomato.Infrastructure.APIClients.Payment;

public sealed class VnPayPaymentClient : IPaymentClient, IVnPaySignatureVerifier
{
    private const double UsdToVndRate = 25000.0;
    private readonly IConfiguration _configuration;

    public string MethodName { get { return PaymentMethods.VnPay; } }

    public VnPayPaymentClient(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Task<PaymentInitiationResult> InitiatePaymentAsync(PaymentInitiationRequest request, CancellationToken ct = default)
    {
        var tmnCode = (_configuration["VnPay:TmnCode"] ?? _configuration["VNP_TMNCODE"] ?? string.Empty).Trim();
        var secretKey = (_configuration["VnPay:HashSecret"] ?? _configuration["VNP_HASHSECRET"] ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(tmnCode) || string.IsNullOrWhiteSpace(secretKey))
        {
            throw new BusinessRuleException("Cổng thanh toán VNPay chưa được cấu hình (thiếu VNP_TMNCODE / VNP_HASHSECRET). Vui lòng chọn Tiền mặt (COD) hoặc cấu hình VNPay.");
        }
        var vnpUrl = (_configuration["VnPay:Url"] ?? _configuration["VNP_URL"] ?? "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html").Trim();

        var amountVnd = Math.Round(request.AmountUsd * UsdToVndRate, 0, MidpointRounding.AwayFromZero);
        var vnpAmount = (long)Math.Round(amountVnd * 100, 0, MidpointRounding.AwayFromZero);

        var apiBase = string.IsNullOrWhiteSpace(request.ApiBaseUrl) ? "http://localhost:4000" : request.ApiBaseUrl.TrimEnd('/');
        var returnUrl = $"{apiBase}/api/order/vnpay_return";

        var vietnamNow = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7));
        var createDate = vietnamNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);

        var clientIp = string.IsNullOrWhiteSpace(request.ClientIp) || request.ClientIp == "::1"
            ? "127.0.0.1"
            : request.ClientIp.Trim();

        var vnpParams = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["vnp_Amount"] = vnpAmount.ToString(CultureInfo.InvariantCulture),
            ["vnp_Command"] = "pay",
            ["vnp_CreateDate"] = createDate,
            ["vnp_CurrCode"] = "VND",
            ["vnp_IpAddr"] = clientIp,
            ["vnp_Locale"] = "vn",
            ["vnp_OrderInfo"] = $"Thanh toan don hang {request.OrderId}",
            ["vnp_OrderType"] = "other",
            ["vnp_ReturnUrl"] = returnUrl,
            ["vnp_TmnCode"] = tmnCode,
            ["vnp_TxnRef"] = request.OrderId.ToString(CultureInfo.InvariantCulture),
            ["vnp_Version"] = "2.1.0"
        };

        var signData = BuildQueryString(vnpParams);
        var signature = ComputeHmacSha512(secretKey, signData);
        var paymentUrl = $"{vnpUrl}?{signData}&vnp_SecureHash={signature}";
        var paymentInitiationResult = new PaymentInitiationResult(
            true,
            PaymentMethods.VnPay,
            paymentUrl,
            null,
            amountVnd,
            null);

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
        throw new BusinessRuleException("VNPay chưa hỗ trợ hoàn tiền tự động qua API");
    }

    public bool VerifyReturnSignature(IReadOnlyDictionary<string, string> queryParams)
    {
        if (!queryParams.TryGetValue("vnp_SecureHash", out var secureHash) || string.IsNullOrWhiteSpace(secureHash))
        {
            return false;
        }

        var secretKey = (_configuration["VnPay:HashSecret"] ?? _configuration["VNP_HASHSECRET"] ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(secretKey))
        {
            return false;
        }

        var sorted = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (k, v) in queryParams)
        {
            if (string.Equals(k, "vnp_SecureHash", StringComparison.Ordinal) ||
                string.Equals(k, "vnp_SecureHashType", StringComparison.Ordinal))
            {
                continue;
            }
            sorted[k] = v;
        }

        var signData = BuildQueryString(sorted);
        var expectedHash = ComputeHmacSha512(secretKey, signData);

        try
        {
            var expectedBytes = Convert.FromHexString(expectedHash);
            var actualBytes = Convert.FromHexString(secureHash.Trim());
            return expectedBytes.Length == actualBytes.Length &&
                   CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
        }
        catch
        {
            return false;
        }
    }

    public static string ComputeHmacSha512(string secretKey, string signData)
    {
        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(secretKey));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(signData));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string BuildQueryString(SortedDictionary<string, string> sortedParams)
    {
        return string.Join("&", sortedParams
            .Where(kv => !string.IsNullOrEmpty(kv.Value))
            .Select(kv => $"{WebUtility.UrlEncode(kv.Key)}={WebUtility.UrlEncode(kv.Value)}"));
    }
}
