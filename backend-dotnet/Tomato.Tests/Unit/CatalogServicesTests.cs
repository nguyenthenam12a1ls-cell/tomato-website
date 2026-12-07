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
using Tomato.Infrastructure.APIClients.Geo;
using Tomato.Infrastructure.Security;

namespace Tomato.Tests.Unit;

public sealed class CatalogServicesTests
{
    private static JwtTokenGenerator CreateJwtGenerator()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Secret"] = "tomato-unit-test-secret-key-at-least-32-chars",
                ["Jwt:ExpiryDays"] = "7"
            })
            .Build();
        return new JwtTokenGenerator(config);
    }

    [Fact]
    public async Task FlashSaleService_EnsureActive_ShouldNotRotateWhenActiveExists()
    {
        var repo = new Mock<IFlashSaleRepository>();
        var cache = new Mock<ICacheService>();
        var audit = new Mock<IAuditLogRepository>();

        repo.Setup(r => r.FindActiveWithFoodAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<FlashSale>
            {
                new()
                {
                    Id = 1,
                    FoodId = 10,
                    DiscountPercent = 20,
                    SalePrice = 8.0,
                    IsActive = true,
                    EndsAt = DateTime.UtcNow.AddHours(4),
                    Food = new Food { Id = 10, Name = "Pho", Price = 10.0 }
                }
            });

        var svc = new FlashSaleService(repo.Object, cache.Object, audit.Object);
        var result = await svc.EnsureActiveFlashSalesAsync();

        result.Rotated.Should().BeFalse();
        result.FlashSales.Should().HaveCount(1);
        repo.Verify(r => r.ReplaceActiveBatchAsync(It.IsAny<IReadOnlyList<FlashSale>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task FlashSaleService_RotateRandom_ShouldSelect8ItemsFor8HoursAndClearFoodsCache()
    {
        var repo = new Mock<IFlashSaleRepository>();
        var cache = new Mock<ICacheService>();
        var audit = new Mock<IAuditLogRepository>();

        var foods = Enumerable.Range(1, 15)
            .Select(i => new Food { Id = i, Name = $"Dish {i}", Price = 10.0 + i, IsAvailable = true, StockQuantity = 20 })
            .ToList();

        repo.Setup(r => r.FindAvailableFoodsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(foods);

        IReadOnlyList<FlashSale>? savedBatch = null;
        repo.Setup(r => r.ReplaceActiveBatchAsync(It.IsAny<IReadOnlyList<FlashSale>>(), It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyList<FlashSale>, CancellationToken>((entries, _) => savedBatch = entries)
            .ReturnsAsync((IReadOnlyList<FlashSale> entries, CancellationToken _) => entries);

        var svc = new FlashSaleService(repo.Object, cache.Object, audit.Object);
        var result = await svc.RotateRandomFlashSalesAsync(8, 8, new ActorContext(1, UserRoles.Admin));

        result.Rotated.Should().BeTrue();
        savedBatch.Should().NotBeNull();
        savedBatch!.Should().HaveCount(8);
        savedBatch!.Select(x => x.FoodId).Should().OnlyHaveUniqueItems();
        foreach (var entry in savedBatch!)
        {
            FlashSaleDefaults.DiscountPool.Should().Contain((int)entry.DiscountPercent);
            entry.EndsAt.Should().BeAfter(DateTime.UtcNow.AddHours(7.9));
            entry.EndsAt.Should().BeBefore(DateTime.UtcNow.AddHours(8.1));
            entry.IsActive.Should().BeTrue();
        }

        cache.Verify(c => c.RemoveAsync(CacheKeys.FoodsAll, It.IsAny<CancellationToken>()), Times.Once);
        audit.Verify(a => a.LogActionAsync(1, UserRoles.Admin, "FLASH_SALE_ROTATE", "FlashSale", "auto-8h", It.IsAny<object>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UserService_LoginAndResetPassword_ShouldEnforceSecurityRules()
    {
        var userRepo = new Mock<IUserRepository>();
        var email = new Mock<IEmailClient>();
        var storage = new Mock<IFileStorageService>();
        var hasher = new BCryptPasswordHasher();
        var jwt = CreateJwtGenerator();

        var blockedUser = new User { Id = 2, Email = "blocked@tomato.vn", Password = hasher.Hash("Pass@123"), Status = UserStatuses.Blocked };
        var activeUser = new User { Id = 3, Email = "active@tomato.vn", Password = hasher.Hash("Pass@123"), Role = UserRoles.User, Status = UserStatuses.Active };

        userRepo.Setup(r => r.FindByEmailAsync("blocked@tomato.vn", It.IsAny<CancellationToken>())).ReturnsAsync(blockedUser);
        userRepo.Setup(r => r.FindByEmailAsync("active@tomato.vn", It.IsAny<CancellationToken>())).ReturnsAsync(activeUser);
        userRepo.Setup(r => r.FindByIdAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(activeUser);
        userRepo.Setup(r => r.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>())).ReturnsAsync((User u, CancellationToken _) => u);

        var svc = new UserService(userRepo.Object, hasher, jwt, email.Object, storage.Object);

        await FluentActions.Invoking(() => svc.LoginAsync(new LoginRequest { Email = "blocked@tomato.vn", Password = "Pass@123" }))
            .Should().ThrowAsync<ForbiddenAccessException>();

        await FluentActions.Invoking(() => svc.LoginAsync(new LoginRequest { Email = "active@tomato.vn", Password = "Wrong" }))
            .Should().ThrowAsync<UnauthorizedDomainException>();

        var loginToken = await svc.LoginAsync(new LoginRequest { Email = "active@tomato.vn", Password = "Pass@123" });
        loginToken.Should().NotBeNullOrWhiteSpace();

        var resetToken = jwt.GeneratePasswordResetToken(3);
        await svc.ResetPasswordAsync(resetToken, "NewPass@1234");
        hasher.Verify("NewPass@1234", activeUser.Password!).Should().BeTrue();
    }

    [Fact]
    public async Task RestaurantService_GetNearby_ShouldSortByHaversineAndFallbackWhenRadiusExcludesAll()
    {
        var repo = new Mock<IRestaurantRepository>();
        var cache = new Mock<ICacheService>();
        var audit = new Mock<IAuditLogRepository>();
        var storage = new Mock<IFileStorageService>();
        var geo = new NominatimGeoClient();

        repo.Setup(r => r.FindWithLocationFilterAsync(null, null, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Restaurant>
            {
                new() { Id = 1, Name = "Far", Latitude = 10.7769, Longitude = 106.7009, ApprovalStatus = ApprovalStatuses.Approved, Tags = "[\"Southern\"]" },
                new() { Id = 2, Name = "Near", Latitude = 21.0350, Longitude = 105.8500, ApprovalStatus = ApprovalStatuses.Approved, Tags = "[\"Northern\"]" }
            });

        var svc = new RestaurantService(repo.Object, geo, storage.Object, cache.Object, audit.Object);

        var nearbyRes = await svc.GetNearbyRestaurantsAsync(new NearbyRestaurantsQuery { Lat = 21.0285, Lng = 105.8542, Radius = "10" });
        nearbyRes.NearbyCount.Should().Be(1);
        nearbyRes.FallbackToAll.Should().BeFalse();
        nearbyRes.Restaurants[0].Name.Should().Be("Near");
        nearbyRes.Restaurants[0].EstimatedDeliveryTime.Should().NotBeNullOrWhiteSpace();

        var fallbackRes = await svc.GetNearbyRestaurantsAsync(new NearbyRestaurantsQuery { Lat = 16.0544, Lng = 108.2022, Radius = "1" });
        fallbackRes.NearbyCount.Should().Be(0);
        fallbackRes.FallbackToAll.Should().BeTrue();
        fallbackRes.Restaurants.Should().HaveCount(2);
    }
}
