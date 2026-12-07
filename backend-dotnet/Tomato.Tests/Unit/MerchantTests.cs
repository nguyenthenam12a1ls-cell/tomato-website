using FluentAssertions;
using Moq;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.Interfaces.ExternalServices;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Services.Implementations;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;

namespace Tomato.Tests.Unit;

public sealed class MerchantTests
{
    private static MerchantService CreateService(Mock<IMerchantRepository> repo) =>
        new(
            repo.Object,
            new Mock<IFoodService>().Object,
            new Mock<IFileStorageService>().Object,
            new Mock<ICacheService>().Object,
            new Mock<IAuditLogRepository>().Object);

    [Fact]
    public async Task MerchantService_ShouldBlockCrossRestaurantFoodAndOrderMutationsWith403()
    {
        var repo = new Mock<IMerchantRepository>();
        repo.Setup(r => r.FindFoodByIdAsync(200, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Food { Id = 200, Name = "Other Dish", RestaurantId = 2 });

        repo.Setup(r => r.FindOrderByIdAsync(300, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Order { Id = 300, RestaurantId = 2, Status = OrderStatuses.Processing });

        var svc = CreateService(repo);

        await FluentActions.Invoking(() =>
                svc.UpdateFoodAsync(10, 1, 200, new UpdateFoodRequest { Name = "Hack" }, null))
            .Should().ThrowAsync<ForbiddenAccessException>();

        await FluentActions.Invoking(() =>
                svc.UpdateFoodInventoryAsync(10, 1, 200, new UpdateMerchantInventoryRequest { StockQuantity = 5 }))
            .Should().ThrowAsync<ForbiddenAccessException>();

        await FluentActions.Invoking(() =>
                svc.DeleteFoodAsync(10, 1, 200))
            .Should().ThrowAsync<ForbiddenAccessException>();

        await FluentActions.Invoking(() =>
                svc.UpdateOrderStatusAsync(10, 1, 300, OrderStatuses.OutForDelivery))
            .Should().ThrowAsync<ForbiddenAccessException>();
    }

    [Fact]
    public async Task UpdateOrderStatus_ShouldRejectFinalStatesAndRestoreStockOnCancel()
    {
        var repo = new Mock<IMerchantRepository>();

        repo.Setup(r => r.FindOrderByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Order { Id = 10, RestaurantId = 1, Status = OrderStatuses.Delivered });

        repo.Setup(r => r.FindOrderByIdAsync(11, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Order { Id = 11, RestaurantId = 1, Status = OrderStatuses.Processing });

        repo.Setup(r => r.UpdateOrderStatusTxAsync(11, OrderStatuses.Cancelled, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Order { Id = 11, RestaurantId = 1, Status = OrderStatuses.Cancelled });

        var svc = CreateService(repo);

        await FluentActions.Invoking(() =>
                svc.UpdateOrderStatusAsync(5, 1, 10, OrderStatuses.Processing))
            .Should().ThrowAsync<BusinessRuleException>();

        await FluentActions.Invoking(() =>
                svc.UpdateOrderStatusAsync(5, 1, 11, "InvalidStatus"))
            .Should().ThrowAsync<BusinessRuleException>();

        var result = await svc.UpdateOrderStatusAsync(5, 1, 11, OrderStatuses.Cancelled);
        result.Status.Should().Be(OrderStatuses.Cancelled);
        repo.Verify(r => r.UpdateOrderStatusTxAsync(11, OrderStatuses.Cancelled, true, It.IsAny<CancellationToken>()), Times.Once);
    }
}
