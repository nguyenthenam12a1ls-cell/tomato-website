using FluentAssertions;
using Moq;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.Interfaces.ExternalServices;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Services.Implementations;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;

namespace Tomato.Tests.Unit;

public sealed class AdminCmsTests
{
    [Fact]
    public async Task AdminService_SelfDemotionOrBlock_ShouldThrow400()
    {
        var adminRepo = new Mock<IAdminRepository>();
        var svc = new AdminService(
            adminRepo.Object,
            new Mock<IAuditLogRepository>().Object,
            new Mock<IAuditLogQueryRepository>().Object,
            new Mock<IPaymentClientFactory>().Object,
            new Mock<ICacheService>().Object);

        await FluentActions.Invoking(() => svc.UpdateUserRoleAsync(1, 1, UserRoles.User))
            .Should().ThrowAsync<BusinessRuleException>();

        await FluentActions.Invoking(() => svc.UpdateUserStatusAsync(1, 1, UserStatuses.Blocked))
            .Should().ThrowAsync<BusinessRuleException>();
    }

    [Fact]
    public async Task AdminService_RefundOrder_WhenStripeFails_ShouldNotMarkOrderRefundedInDb()
    {
        var adminRepo = new Mock<IAdminRepository>();
        var auditRepo = new Mock<IAuditLogRepository>();
        var paymentFactory = new Mock<IPaymentClientFactory>();
        var stripeClient = new Mock<IPaymentClient>();
        var order = new Order
            {
                Id = 55,
                PaymentMethod = PaymentMethods.Stripe,
                PaymentTransactionId = "cs_live_test",
                PaymentStatus = PaymentStatuses.Paid,
                OriginalAmount = 30.0
            };

        adminRepo.Setup(r => r.FindOrderByIdAsync(55, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);

        adminRepo.Setup(r => r.TryBeginRefundAsync(55, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        stripeClient.Setup(c => c.RefundAsync("cs_live_test", 30.0, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new BusinessRuleException("Hoàn tiền Stripe thất bại"));
        paymentFactory.Setup(f => f.GetClient(PaymentMethods.Stripe)).Returns(stripeClient.Object);

        var svc = new AdminService(
            adminRepo.Object,
            auditRepo.Object,
            new Mock<IAuditLogQueryRepository>().Object,
            paymentFactory.Object,
            new Mock<ICacheService>().Object);

        await FluentActions.Invoking(() => svc.RefundOrderAsync(1, 55, new RefundOrderRequest { Reason = "Customer requested" }))
            .Should().ThrowAsync<BusinessRuleException>();

        adminRepo.Verify(r => r.RevertRefundClaimAsync(55, PaymentStatuses.Paid, false, It.IsAny<CancellationToken>()), Times.Once);
        adminRepo.Verify(r => r.UpdateOrderPaymentStatusAsync(
            It.IsAny<int>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string?>(), It.IsAny<double?>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task AdminService_RefundOrder_WhenConcurrentClaimFails_ShouldRejectSecondRefund()
    {
        var adminRepo = new Mock<IAdminRepository>();
        var order = new Order
            {
                Id = 56,
                PaymentMethod = PaymentMethods.Cod,
                PaymentStatus = PaymentStatuses.Paid,
                Payment = true,
                OriginalAmount = 25.0
            };
        adminRepo.Setup(r => r.FindOrderByIdAsync(56, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);
        adminRepo.Setup(r => r.TryBeginRefundAsync(56, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var svc = new AdminService(
            adminRepo.Object,
            new Mock<IAuditLogRepository>().Object,
            new Mock<IAuditLogQueryRepository>().Object,
            new Mock<IPaymentClientFactory>().Object,
            new Mock<ICacheService>().Object);

        await FluentActions.Invoking(() => svc.RefundOrderAsync(1, 56, new RefundOrderRequest { Reason = "Duplicate race" }))
            .Should().ThrowAsync<BusinessRuleException>();

        adminRepo.Verify(r => r.UpdateOrderPaymentStatusAsync(
            It.IsAny<int>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string?>(), It.IsAny<double?>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task AdminService_BusinessAnalytics_ShouldComputeGmvAndCommissionCorrectly()
    {
        var adminRepo = new Mock<IAdminRepository>();
        var adminAnalyticsRawData = new AdminAnalyticsRawData(
                2026,
                [new Restaurant { Id = 1, Name = "Pho Ha Noi", CommissionRate = 10.0 }],
                [
                    new Order { Id = 1, RestaurantId = 1, OriginalAmount = 100.0, Status = OrderStatuses.Delivered, Payment = true, PaymentStatus = PaymentStatuses.Paid, CreatedAt = new DateTime(2026, 2, 10, 0, 0, 0, DateTimeKind.Utc) },
                    new Order { Id = 2, RestaurantId = 1, OriginalAmount = 50.0, Status = OrderStatuses.Cancelled, Payment = false, PaymentStatus = PaymentStatuses.Pending, CreatedAt = new DateTime(2026, 2, 11, 0, 0, 0, DateTimeKind.Utc) }
                ],
                [new AdminTopDishRaw("Pho Bo", 4)]);
        adminRepo.Setup(r => r.GetBusinessAnalyticsRawDataAsync(2026, It.IsAny<CancellationToken>()))
            .ReturnsAsync(adminAnalyticsRawData);

        var svc = new AdminService(
            adminRepo.Object,
            new Mock<IAuditLogRepository>().Object,
            new Mock<IAuditLogQueryRepository>().Object,
            new Mock<IPaymentClientFactory>().Object,
            new Mock<ICacheService>().Object);

        var res = await svc.GetBusinessAnalyticsAsync(2026);

        res.Summary.TotalOrders.Should().Be(2);
        res.Summary.CancelledOrders.Should().Be(1);
        res.Summary.CancellationRatePercent.Should().Be(50.0);
        res.Summary.GrossRevenueUsd.Should().Be(100.0);
        res.Summary.PlatformCommissionUsd.Should().Be(10.0);
        res.QuarterlyRevenue[0].RevenueUsd.Should().Be(100.0);
    }

    [Fact]
    public async Task MediaService_ShouldRejectPathTraversalAndInUseDeletionUnlessForced()
    {
        var storage = new Mock<IFileStorageService>();
        var adminRepo = new Mock<IAdminRepository>();
        var auditRepo = new Mock<IAuditLogRepository>();

        storage.Setup(s => s.FileExists("banner-used.png")).Returns(true);
        storage.Setup(s => s.DeleteFile("banner-used.png")).Returns(true);
        adminRepo.Setup(r => r.CollectMediaReferencesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["banner-used.png"] = ["Banner: Summer Sale"]
            });

        var svc = new MediaService(storage.Object, adminRepo.Object, auditRepo.Object);

        await FluentActions.Invoking(() => svc.DeleteMediaFileAsync("../secret.txt", false, new ActorContext(1, UserRoles.Admin)))
            .Should().ThrowAsync<BusinessRuleException>();

        await FluentActions.Invoking(() => svc.DeleteMediaFileAsync("banner-used.png", false, new ActorContext(1, UserRoles.Admin)))
            .Should().ThrowAsync<ConflictException>();
        var actorContext = new ActorContext(1, UserRoles.Admin);

        var forced = await svc.DeleteMediaFileAsync("banner-used.png", true, actorContext);
        forced.Filename.Should().Be("banner-used.png");
    }
}
