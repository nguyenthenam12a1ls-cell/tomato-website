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

public sealed class StripePaymentClient : IPaymentClient, IStripeWebhookParser, IDisposable
{
    private readonly IConfiguration _configuration;
    private readonly HttpClient _httpClient;

    public string MethodName { get { return PaymentMethods.Stripe; } }

    public StripePaymentClient(IConfiguration configuration, HttpMessageHandler? testHandler = null)
    {
        _configuration = configuration;
        _httpClient = testHandler is not null
            ? new HttpClient(testHandler)
            : new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(10) })
            {
                Timeout = TimeSpan.FromSeconds(15)
            };
    }

    public async Task<PaymentInitiationResult> InitiatePaymentAsync(PaymentInitiationRequest request, CancellationToken ct = default)
    {
        var secretKey = GetSecretKey();
        var frontendUrl = string.IsNullOrWhiteSpace(request.FrontendUrl) ? "http://localhost:5173" : request.FrontendUrl.TrimEnd('/');

        var formPairs = new List<KeyValuePair<string, string>>
        {
            new("mode", "payment"),
            new("client_reference_id", request.OrderId.ToString(CultureInfo.InvariantCulture)),
            new("metadata[orderId]", request.OrderId.ToString(CultureInfo.InvariantCulture)),
            new("success_url", $"{frontendUrl}/verify?success=true&orderId={request.OrderId}&session_id={{CHECKOUT_SESSION_ID}}"),
            new("cancel_url", $"{frontendUrl}/verify?success=false&orderId={request.OrderId}")
        };

        AppendLineItemsFormParams(formPairs, request);

        using var httpReq = new HttpRequestMessage(HttpMethod.Post, "https://api.stripe.com/v1/checkout/sessions")
        {
            Content = new FormUrlEncodedContent(formPairs)
        };
        httpReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);

        using var httpRes = await _httpClient.SendAsync(httpReq, ct);
        var body = await httpRes.Content.ReadAsStringAsync(ct);
        if (!httpRes.IsSuccessStatusCode)
        {
            throw new BusinessRuleException($"Lỗi tạo phiên thanh toán Stripe ({(int)httpRes.StatusCode})");
        }

        using var doc = JsonDocument.Parse(body);
        var sessionId = doc.RootElement.GetProperty("id").GetString();
        var sessionUrl = doc.RootElement.GetProperty("url").GetString();

        return new PaymentInitiationResult(true, PaymentMethods.Stripe, sessionUrl, sessionId, null, null);
    }

    public async Task<bool> VerifySessionPaidAsync(string sessionId, CancellationToken ct = default)
    {
        using var doc = await RetrieveCheckoutSessionAsync(sessionId, ct);
        if (doc is null)
        {
            return false;
        }
        return doc.RootElement.TryGetProperty("payment_status", out var statusEl) &&
               string.Equals(statusEl.GetString(), "paid", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<string?> TryGetReusableCheckoutUrlAsync(string sessionId, CancellationToken ct = default)
    {
        try
        {
            using var doc = await RetrieveCheckoutSessionAsync(sessionId, ct);
            if (doc is null)
            {
                return null;
            }

            var status = doc.RootElement.TryGetProperty("status", out var statusEl) ? statusEl.GetString() : null;
            var url = doc.RootElement.TryGetProperty("url", out var urlEl) ? urlEl.GetString() : null;

            return string.Equals(status, "open", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(url)
                ? url
                : null;
        }
        catch
        {
            return null;
        }
    }

    public async Task<PaymentRefundResult> RefundAsync(string sessionId, double? amountUsd = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            throw new BusinessRuleException("Thiếu mã phiên giao dịch Stripe để hoàn tiền");
        }

        using var sessionDoc = await RetrieveCheckoutSessionAsync(sessionId, ct)
            ?? throw new BusinessRuleException("Không tìm thấy phiên giao dịch Stripe");

        if (!sessionDoc.RootElement.TryGetProperty("payment_intent", out var piEl) ||
            string.IsNullOrWhiteSpace(piEl.GetString()))
        {
            throw new BusinessRuleException("Không tìm thấy PaymentIntent từ giao dịch Stripe này");
        }

        var formPairs = new List<KeyValuePair<string, string>>
        {
            new("payment_intent", piEl.GetString()!)
        };
        if (amountUsd.HasValue && amountUsd.Value > 0)
        {
            var cents = (long)Math.Round(amountUsd.Value * 100, 0, MidpointRounding.AwayFromZero);
            formPairs.Add(new("amount", cents.ToString(CultureInfo.InvariantCulture)));
        }

        using var httpReq = new HttpRequestMessage(HttpMethod.Post, "https://api.stripe.com/v1/refunds")
        {
            Content = new FormUrlEncodedContent(formPairs)
        };
        httpReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", GetSecretKey());

        using var httpRes = await _httpClient.SendAsync(httpReq, ct);
        var body = await httpRes.Content.ReadAsStringAsync(ct);
        if (!httpRes.IsSuccessStatusCode)
        {
            throw new BusinessRuleException("Hoàn tiền Stripe thất bại");
        }

        using var refundDoc = JsonDocument.Parse(body);
        var refundId = refundDoc.RootElement.GetProperty("id").GetString() ?? string.Empty;
        var status = refundDoc.RootElement.TryGetProperty("status", out var st) ? st.GetString() ?? "succeeded" : "succeeded";
        double? refundedUsd = refundDoc.RootElement.TryGetProperty("amount", out var amt) && amt.TryGetInt64(out var centsAmt)
            ? Math.Round(centsAmt / 100.0, 2)
            : amountUsd;

        return new PaymentRefundResult(refundId, status, refundedUsd);
    }

    public StripeWebhookEventData? ParseAndVerify(string rawBody, string? signatureHeader)
    {
        var webhookSecret = _configuration["Stripe:WebhookSecret"] ?? _configuration["STRIPE_WEBHOOK_SECRET"];
        if (string.IsNullOrWhiteSpace(webhookSecret) || string.IsNullOrWhiteSpace(signatureHeader))
        {
            return null;
        }

        string? timestamp = null;
        var signatures = new List<string>();
        foreach (var part in signatureHeader.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var kv = part.Split('=', 2);
            if (kv.Length != 2)
            {
                continue;
            }
            if (kv[0] == "t")
            {
                timestamp = kv[1];
            }
            else if (kv[0] == "v1")
{
    signatures.Add(kv[1]);
}
        }

        if (string.IsNullOrWhiteSpace(timestamp) || signatures.Count == 0 || !long.TryParse(timestamp, out var unixTs))
        {
            return null;
        }

        var toleranceAge = Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - unixTs);
        if (toleranceAge > 300)
        {
            return null;
        }

        var signedPayload = $"{timestamp}.{rawBody}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(webhookSecret));
        var computedBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(signedPayload));

        var signatureValid = signatures.Any(sigHex =>
        {
            try
            {
                var sigBytes = Convert.FromHexString(sigHex);
                return CryptographicOperations.FixedTimeEquals(computedBytes, sigBytes);
            }
            catch
            {
                return false;
            }
        });

        if (!signatureValid)
        {
            return null;
        }

        using var doc = JsonDocument.Parse(rawBody);
        var root = doc.RootElement;
        var eventType = root.TryGetProperty("type", out var typeEl) ? typeEl.GetString() ?? string.Empty : string.Empty;
        if (!root.TryGetProperty("data", out var dataEl) || !dataEl.TryGetProperty("object", out var objEl))
        {
            return new StripeWebhookEventData(eventType, null, null, false);
        }

        var sessionId = objEl.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;
        var isPaid = objEl.TryGetProperty("payment_status", out var psEl) &&
                     string.Equals(psEl.GetString(), "paid", StringComparison.OrdinalIgnoreCase);

        int? orderId = null;
        if (objEl.TryGetProperty("metadata", out var metaEl) &&
            metaEl.TryGetProperty("orderId", out var metaOrderId) &&
            int.TryParse(metaOrderId.GetString(), out var parsedMetaId))
        {
            orderId = parsedMetaId;
        }
        else if (objEl.TryGetProperty("client_reference_id", out var refEl) &&
                 int.TryParse(refEl.GetString(), out var parsedRefId))
        {
            orderId = parsedRefId;
        }

        return new StripeWebhookEventData(eventType, orderId, sessionId, isPaid);
    }

    private async Task<JsonDocument?> RetrieveCheckoutSessionAsync(string sessionId, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(
            HttpMethod.Get,
            $"https://api.stripe.com/v1/checkout/sessions/{Uri.EscapeDataString(sessionId)}");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", GetSecretKey());

        using var res = await _httpClient.SendAsync(req, ct);
        if (!res.IsSuccessStatusCode)
        {
            return null;
        }
        var body = await res.Content.ReadAsStringAsync(ct);
        return JsonDocument.Parse(body);
    }

    private string GetSecretKey()
    {
        var key = _configuration["Stripe:SecretKey"] ?? _configuration["STRIPE_SECRET_KEY"];
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new BusinessRuleException("Cổng thanh toán Stripe chưa được cấu hình (thiếu STRIPE_SECRET_KEY). Vui lòng chọn Tiền mặt (COD) hoặc cấu hình Stripe key.");
        }
        return key;
    }

    private static void AppendLineItemsFormParams(List<KeyValuePair<string, string>> form, PaymentInitiationRequest request)
    {
        if (request.DiscountAmountUsd > 0 && request.AmountUsd > 0)
        {
            var summary = string.Join(", ", request.Items.Select(i => $"{i.Name} x{i.Quantity}"));
            var desc = string.IsNullOrWhiteSpace(request.VoucherCode)
                ? summary
                : $"{summary} (Mã: {request.VoucherCode})";
            var cents = (long)Math.Round(request.AmountUsd * 100, 0, MidpointRounding.AwayFromZero);

            form.Add(new("line_items[0][price_data][currency]", "usd"));
            form.Add(new("line_items[0][price_data][product_data][name]", $"Đơn hàng Tomato #{request.OrderId}"));
            form.Add(new("line_items[0][price_data][product_data][description]", desc));
            form.Add(new("line_items[0][price_data][unit_amount]", cents.ToString(CultureInfo.InvariantCulture)));
            form.Add(new("line_items[0][quantity]", "1"));
            return;
        }

        var idx = 0;
        foreach (var item in request.Items)
        {
            var cents = (long)Math.Round(item.UnitPriceUsd * 100, 0, MidpointRounding.AwayFromZero);
            form.Add(new($"line_items[{idx}][price_data][currency]", "usd"));
            form.Add(new($"line_items[{idx}][price_data][product_data][name]", string.IsNullOrWhiteSpace(item.Name) ? "Món ăn" : item.Name));
            form.Add(new($"line_items[{idx}][price_data][unit_amount]", cents.ToString(CultureInfo.InvariantCulture)));
            form.Add(new($"line_items[{idx}][quantity]", item.Quantity.ToString(CultureInfo.InvariantCulture)));
            idx++;
        }

        if (request.DeliveryFeeUsd > 0)
        {
            var feeCents = (long)Math.Round(request.DeliveryFeeUsd * 100, 0, MidpointRounding.AwayFromZero);
            form.Add(new($"line_items[{idx}][price_data][currency]", "usd"));
            form.Add(new($"line_items[{idx}][price_data][product_data][name]", "Delivery Charges"));
            form.Add(new($"line_items[{idx}][price_data][unit_amount]", feeCents.ToString(CultureInfo.InvariantCulture)));
            form.Add(new($"line_items[{idx}][quantity]", "1"));
            idx++;
        }

        if (request.VatAmountUsd > 0)
        {
            var vatCents = (long)Math.Round(request.VatAmountUsd * 100, 0, MidpointRounding.AwayFromZero);
            form.Add(new($"line_items[{idx}][price_data][currency]", "usd"));
            form.Add(new($"line_items[{idx}][price_data][product_data][name]", "VAT (8%)"));
            form.Add(new($"line_items[{idx}][price_data][unit_amount]", vatCents.ToString(CultureInfo.InvariantCulture)));
            form.Add(new($"line_items[{idx}][quantity]", "1"));
        }
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}
