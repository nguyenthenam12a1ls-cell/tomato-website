using System.Security.Cryptography;
using System.Text;
using System.Web;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.Interfaces.ExternalServices;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Services.Implementations;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;
using Tomato.Infrastructure.APIClients.Payment;

namespace Tomato.Tests.Unit;

public sealed class OrderPaymentTests
{
    private static OrderService CreateOrderService(Mock<IOrderRepository> orderRepo, Mock<IPaymentClientFactory> paymentFactory, Mock<IEmailClient>? email = null, Mock<IVnPaySignatureVerifier>? vnpVerifier = null, Mock<IStripeWebhookParser>? stripeWebhook = null)
    {
        var settings = new Mock<IRuntimeSettingReader>();
        var orderRuntimeSettings = new OrderRuntimeSettings(2.0, 0.08, false);
        settings.Setup(s => s.GetOrderRuntimeSettingsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(orderRuntimeSettings);

        var audit = new Mock<IAuditLogRepository>();
        email ??= new Mock<IEmailClient>();
        vnpVerifier ??= new Mock<IVnPaySignatureVerifier>();
        stripeWebhook ??= new Mock<IStripeWebhookParser>();

        return new OrderService(
            orderRepo.Object,
            paymentFactory.Object,
            vnpVerifier.Object,
            stripeWebhook.Object,
            email.Object,
            settings.Object,
            audit.Object);
    }

    private static PlaceOrderRequest SampleRequest(string method = "stripe", string? idempotencyKey = null, string? voucherCode = null)
    {
        return new()
        {
            PaymentMethod = method,
            Amount = 25.0,
            VoucherCode = voucherCode,
            IdempotencyKey = idempotencyKey,
            Address = new OrderAddressDto
            {
                FirstName = "Test",
                LastName = "User",
                Email = "test@tomato.vn",
                Street = "123 Le Loi",
                City = "Hanoi",
                State = "HN",
                Zipcode = "100000",
                Country = "VN",
                Phone = "0901234567"
            },
            Items = [new PlaceOrderItemRequest { Id = 1, Name = "Pho Bo", Price = 10.0, Quantity = 2 }]
        };
    }

    [Fact]
    public async Task PlaceOrder_WhenPaymentInitiationFails_ShouldAutoRollbackUnpaidOrder()
    {
        var orderRepo = new Mock<IOrderRepository>();
        var paymentFactory = new Mock<IPaymentClientFactory>();
        var stripeClient = new Mock<IPaymentClient>();

        orderRepo.Setup(r => r.FindFoodsWithActiveSaleByIdsAsync(It.IsAny<IReadOnlyList<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Food { Id = 1, Name = "Pho Bo", Price = 10.0, IsAvailable = true, StockQuantity = 50, RestaurantId = 1 }]);

        orderRepo.Setup(r => r.CreateOrderAndClearCartAsync(It.IsAny<Order>(), 5, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Order o, int _, int? _, int? _, CancellationToken _) =>
            {
                o.Id = 777;
                return o;
            });

        stripeClient.Setup(c => c.InitiatePaymentAsync(It.IsAny<PaymentInitiationRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new BusinessRuleException("Stripe API error"));

        paymentFactory.Setup(f => f.GetClient(PaymentMethods.Stripe)).Returns(stripeClient.Object);

        var svc = CreateOrderService(orderRepo, paymentFactory);

        await FluentActions.Invoking(() => svc.PlaceOrderAsync(5, SampleRequest("stripe"), "http://localhost:5173", "http://localhost:4000", "127.0.0.1"))
            .Should().ThrowAsync<BusinessRuleException>();

        orderRepo.Verify(r => r.DeleteUnpaidAndRestoreStockAsync(777, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PlaceOrder_WithIdempotencyKeyAndOpenStripeSession_ShouldReuseExistingSessionUrl()
    {
        var orderRepo = new Mock<IOrderRepository>();
        var paymentFactory = new Mock<IPaymentClientFactory>();
        var stripeClient = new Mock<IPaymentClient>();
        var order = new Order
            {
                Id = 88,
                UserId = 5,
                Payment = false,
                PaymentMethod = PaymentMethods.Stripe,
                PaymentTransactionId = "cs_test_open_999",
                OriginalAmount = 23.6,
                Amount = 23.6,
                Currency = "usd"
            };

        orderRepo.Setup(r => r.FindByIdempotencyKeyAsync("idem-123", It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);

        stripeClient.Setup(c => c.TryGetReusableCheckoutUrlAsync("cs_test_open_999", It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://checkout.stripe.com/pay/cs_test_open_999");

        paymentFactory.Setup(f => f.GetClient(PaymentMethods.Stripe)).Returns(stripeClient.Object);

        var svc = CreateOrderService(orderRepo, paymentFactory);
        var outcome = await svc.PlaceOrderAsync(5, SampleRequest("stripe", "idem-123"), "http://localhost:5173", "http://localhost:4000", "127.0.0.1");

        outcome.Deduplicated.Should().BeTrue();
        outcome.Payload.SessionUrl.Should().Be("https://checkout.stripe.com/pay/cs_test_open_999");
        stripeClient.Verify(c => c.InitiatePaymentAsync(It.IsAny<PaymentInitiationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PlaceOrder_WithItemsFromMultipleRestaurants_ShouldThrow400()
    {
        var orderRepo = new Mock<IOrderRepository>();
        var paymentFactory = new Mock<IPaymentClientFactory>();
        var codPaymentClient = new CodPaymentClient();
        paymentFactory.Setup(f => f.GetClient("cod")).Returns(codPaymentClient);

        orderRepo.Setup(r => r.FindFoodsWithActiveSaleByIdsAsync(It.IsAny<IReadOnlyList<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new Food { Id = 1, Name = "A", Price = 10, IsAvailable = true, StockQuantity = 10, RestaurantId = 1 },
                new Food { Id = 2, Name = "B", Price = 10, IsAvailable = true, StockQuantity = 10, RestaurantId = 2 }
            ]);

        var req = SampleRequest("cod");
        var placeOrderItemRequest = new PlaceOrderItemRequest { Id = 2, Name = "B", Price = 10, Quantity = 1 };
        req.Items.Add(placeOrderItemRequest);

        var svc = CreateOrderService(orderRepo, paymentFactory);
        await FluentActions.Invoking(() => svc.PlaceOrderAsync(1, req, "http://localhost:5173", "http://localhost:4000", "127.0.0.1"))
            .Should().ThrowAsync<BusinessRuleException>()
            .WithMessage("*một nhà hàng*");
    }

    [Fact]
    public async Task VnPayClient_ShouldSignWithHmacSha512AndDetectTampering()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["VnPay:TmnCode"] = "TOMATO01",
                ["VnPay:HashSecret"] = "TEST_VNPAY_SECRET_KEY_123456",
                ["VnPay:Url"] = "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html"
            })
            .Build();

        var client = new VnPayPaymentClient(config);
        var paymentInitiationRequest = new PaymentInitiationRequest(
            42, 10.0, 250000, 2.0, 0.8, 0, "vnd", "http://localhost:5173", "http://localhost:4000", "127.0.0.1", null, []);
        var res = await client.InitiatePaymentAsync(paymentInitiationRequest);

        res.AmountVnd.Should().Be(250000);
        res.PaymentUrl.Should().StartWith("https://sandbox.vnpayment.vn/paymentv2/vpcpay.html?");

        var query = HttpUtility.ParseQueryString(new Uri(res.PaymentUrl!).Query);
        var dict = query.AllKeys!.Where(k => k is not null).ToDictionary(k => k!, k => query[k]!);

        client.VerifyReturnSignature(dict).Should().BeTrue();

        dict["vnp_Amount"] = "100";
        client.VerifyReturnSignature(dict).Should().BeFalse();
    }

    [Fact]
    public void StripeWebhookParser_ShouldVerifyValidSignatureAndRejectTamperedPayload()
    {
        const string webhookSecret = "whsec_test_secret_123";
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Stripe:WebhookSecret"] = webhookSecret,
                ["Stripe:SecretKey"] = "sk_test_dummy"
            })
            .Build();

        using var client = new StripePaymentClient(config);
        var rawBody = """{"type":"checkout.session.completed","data":{"object":{"id":"cs_test_1","payment_status":"paid","metadata":{"orderId":"99"}}}}""";
        var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(webhookSecret));
        var sig = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{ts}.{rawBody}"))).ToLowerInvariant();
        var header = $"t={ts},v1={sig}";

        var parsed = client.ParseAndVerify(rawBody, header);
        parsed.Should().NotBeNull();
        parsed!.OrderId.Should().Be(99);
        parsed.SessionId.Should().Be("cs_test_1");
        parsed.IsPaid.Should().BeTrue();

        var tampered = client.ParseAndVerify(rawBody.Replace("99", "100"), header);
        tampered.Should().BeNull();
    }

    [Fact]
    public async Task VerifyOrder_ShouldRejectUnverifiedVnpayAndCodAndMissingStripeSession()
    {
        var orderRepo = new Mock<IOrderRepository>();
        var paymentFactory = new Mock<IPaymentClientFactory>();
        var order = new Order { Id = 101, UserId = 5, Payment = false, PaymentMethod = PaymentMethods.VnPay };

        orderRepo.Setup(r => r.FindByIdAsync(101, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);
        var order2 = new Order { Id = 102, UserId = 5, Payment = false, PaymentMethod = PaymentMethods.Cod };
        orderRepo.Setup(r => r.FindByIdAsync(102, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order2);
        var order3 = new Order { Id = 103, UserId = 5, Payment = false, PaymentMethod = PaymentMethods.Stripe, PaymentTransactionId = null };
        orderRepo.Setup(r => r.FindByIdAsync(103, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order3);

        var svc = CreateOrderService(orderRepo, paymentFactory);

        await FluentActions.Invoking(() => svc.VerifyOrderAsync(101, true, 5, null))
            .Should().ThrowAsync<BusinessRuleException>();
        await FluentActions.Invoking(() => svc.VerifyOrderAsync(102, true, 5, null))
            .Should().ThrowAsync<BusinessRuleException>();
        await FluentActions.Invoking(() => svc.VerifyOrderAsync(103, true, 5, ""))
            .Should().ThrowAsync<BusinessRuleException>();

        orderRepo.Verify(r => r.MarkPaidAtomicAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleVnpayReturn_WithInvalidSignature_ShouldNeverDeleteOrder()
    {
        var orderRepo = new Mock<IOrderRepository>();
        var paymentFactory = new Mock<IPaymentClientFactory>();
        var vnpVerifier = new Mock<IVnPaySignatureVerifier>();

        vnpVerifier.Setup(v => v.VerifyReturnSignature(It.IsAny<IReadOnlyDictionary<string, string>>())).Returns(false);

        var svc = CreateOrderService(orderRepo, paymentFactory, vnpVerifier: vnpVerifier);
        var ok = await svc.HandleVnpayReturnAsync(new Dictionary<string, string>
        {
            ["vnp_TxnRef"] = "200",
            ["vnp_ResponseCode"] = "00",
            ["vnp_SecureHash"] = "tampered"
        });

        ok.Should().BeFalse();
        orderRepo.Verify(r => r.DeleteUnpaidAndRestoreStockAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        orderRepo.Verify(r => r.MarkPaidAtomicAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateOrderStatus_ShouldRejectInvalidAndTerminalTransitionsAndRestoreOnCancel()
    {
        var orderRepo = new Mock<IOrderRepository>();
        var paymentFactory = new Mock<IPaymentClientFactory>();
        var order = new Order { Id = 301, Status = OrderStatuses.Cancelled };

        orderRepo.Setup(r => r.FindByIdAsync(301, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);
        var order2 = new Order { Id = 302, Status = OrderStatuses.Processing };
        orderRepo.Setup(r => r.FindByIdAsync(302, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order2);
        orderRepo.Setup(r => r.UpdateStatusTransitionAsync(302, OrderStatuses.Cancelled, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var svc = CreateOrderService(orderRepo, paymentFactory);

        await FluentActions.Invoking(() => svc.UpdateOrderStatusAsync(302, "ArbitraryStatus", new ActorContext(1, UserRoles.Admin)))
            .Should().ThrowAsync<BusinessRuleException>();
        await FluentActions.Invoking(() => svc.UpdateOrderStatusAsync(301, OrderStatuses.Delivered, new ActorContext(1, UserRoles.Admin)))
            .Should().ThrowAsync<BusinessRuleException>();
        var actorContext = new ActorContext(1, UserRoles.Admin);

        await svc.UpdateOrderStatusAsync(302, OrderStatuses.Cancelled, actorContext);
        orderRepo.Verify(r => r.UpdateStatusTransitionAsync(302, OrderStatuses.Cancelled, true, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PlaceOrder_WithBulkQuantity_ShouldApplyAutomatic5And10PercentTierDiscounts()
    {
        var orderRepo = new Mock<IOrderRepository>();
        var paymentFactory = new Mock<IPaymentClientFactory>();
        var stripeClient = new Mock<IPaymentClient>();

        orderRepo.Setup(r => r.FindFoodsWithActiveSaleByIdsAsync(It.IsAny<IReadOnlyList<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Food { Id = 1, Name = "Pho Bo", Price = 20.0, IsAvailable = true, StockQuantity = 50, RestaurantId = 1 }]);

        Order? capturedOrder = null;
        orderRepo.Setup(r => r.CreateOrderAndClearCartAsync(It.IsAny<Order>(), 5, It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Order o, int _, int? _, int? _, CancellationToken _) =>
            {
                o.Id = 901;
                capturedOrder = o;
                return o;
            });
        var voucher = new Voucher
            {
                Id = 2,
                Code = "TOMATO5",
                Discount = 5,
                DiscountType = "fixed",
                MinOrder = 25,
                MaxUses = 100,
                UsedCount = 0,
                IsActive = true,
                ExpiresAt = DateTime.UtcNow.AddDays(10)
            };

        orderRepo.Setup(r => r.FindVoucherByCodeAsync("TOMATO5", It.IsAny<CancellationToken>()))
            .ReturnsAsync(voucher);
        var paymentInitiationResult = new PaymentInitiationResult(true, PaymentMethods.Stripe, "https://checkout.stripe.com/pay/cs_bulk", "cs_bulk", null, null);

        stripeClient.Setup(c => c.InitiatePaymentAsync(It.IsAny<PaymentInitiationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(paymentInitiationResult);
        paymentFactory.Setup(f => f.GetClient(PaymentMethods.Stripe)).Returns(stripeClient.Object);

        var svc = CreateOrderService(orderRepo, paymentFactory);

        // 3 items -> 5% bulk discount on $60 = $3.00
        var req3 = SampleRequest("stripe");
        req3.Items = [new PlaceOrderItemRequest { Id = 1, Name = "Pho Bo", Price = 20.0, Quantity = 3 }];
        await svc.PlaceOrderAsync(5, req3, "http://localhost:5173", "http://localhost:4000", "127.0.0.1");
        capturedOrder.Should().NotBeNull();
        capturedOrder!.DiscountAmount.Should().Be(3.0);

        // 5 items + TOMATO5 ($5) -> 10% of $100 ($10) + $5 = $15.00
        var req5 = SampleRequest("stripe", voucherCode: "TOMATO5");
        req5.Items = [new PlaceOrderItemRequest { Id = 1, Name = "Pho Bo", Price = 20.0, Quantity = 5 }];
        await svc.PlaceOrderAsync(5, req5, "http://localhost:5173", "http://localhost:4000", "127.0.0.1");
        capturedOrder!.DiscountAmount.Should().Be(15.0);
        capturedOrder.VoucherCode.Should().Be("TOMATO5");
    }

    [Fact]
    public async Task PlaceOrder_WithCustomizations_ShouldIgnoreFrontendPriceAndPersistSnapshot()
    {
        var orderRepo = new Mock<IOrderRepository>();
        var paymentFactory = new Mock<IPaymentClientFactory>();
        var stripeClient = new Mock<IPaymentClient>();

        orderRepo.Setup(r => r.FindFoodsWithActiveSaleByIdsAsync(It.IsAny<IReadOnlyList<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Food { Id = 1, Name = "Pho Bo", Price = 10.0, Category = "Châu Á", IsAvailable = true, StockQuantity = 50, RestaurantId = 1 }]);

        Order? capturedOrder = null;
        orderRepo.Setup(r => r.CreateOrderAndClearCartAsync(It.IsAny<Order>(), 5, It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Order o, int _, int? _, int? _, CancellationToken _) =>
            {
                o.Id = 902;
                capturedOrder = o;
                return o;
            });
        var paymentInitiationResult = new PaymentInitiationResult(true, PaymentMethods.Stripe, "https://checkout.stripe.com/pay/cs_custom", "cs_custom", null, null);

        stripeClient.Setup(c => c.InitiatePaymentAsync(It.IsAny<PaymentInitiationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(paymentInitiationResult);
        paymentFactory.Setup(f => f.GetClient(PaymentMethods.Stripe)).Returns(stripeClient.Object);

        var svc = CreateOrderService(orderRepo, paymentFactory);

        // Frontend tries to forge price = 0.01; backend must compute 10 + 4 (Size L) + 1.5 (cheese) + 1.0 (egg) = 16.50
        var req = SampleRequest("stripe");
        req.Items =
        [
            new PlaceOrderItemRequest
            {
                Id = 1,
                Name = "Pho Bo",
                Price = 0.01,
                Quantity = 2,
                Customization = new FoodCustomizationSelectionRequest
                {
                    SizeCode = "L",
                    ToppingCodes = ["cheese", "egg"],
                    SpiceLevel = "Cay vừa",
                    ExcludedIngredients = ["Hành lá"]
                }
            }
        ];

        await svc.PlaceOrderAsync(5, req, "http://localhost:5173", "http://localhost:4000", "127.0.0.1");

        capturedOrder.Should().NotBeNull();
        capturedOrder!.Subtotal.Should().Be(33.0);
        var orderItem = capturedOrder.Items.Should().ContainSingle().Subject;
        orderItem.BasePrice.Should().Be(10.0);
        orderItem.FoodPrice.Should().Be(16.5);
        orderItem.OptionsSummary.Should().Contain("Size L").And.Contain("Phô mai Mozzarella").And.Contain("Cay vừa").And.Contain("Hành lá");
        orderItem.OptionsJson.Should().Contain("\"finalUnitPrice\":16.5");

        // Invalid topping code must be rejected by server
        req.Items[0].Customization!.ToppingCodes = ["hacked_free_topping"];
        await FluentActions.Invoking(() => svc.PlaceOrderAsync(5, req, "http://localhost:5173", "http://localhost:4000", "127.0.0.1"))
            .Should().ThrowAsync<BusinessRuleException>();
    }
}
