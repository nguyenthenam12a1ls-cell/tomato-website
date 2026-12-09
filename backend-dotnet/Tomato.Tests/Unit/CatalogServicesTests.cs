using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.Interfaces.ExternalServices;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Services.Implementations;
using Tomato.Application.Services.Interfaces;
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
        var actorContext = new ActorContext(1, UserRoles.Admin);
        var result = await svc.RotateRandomFlashSalesAsync(8, 8, actorContext);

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
        var loginRequest = new LoginRequest { Email = "active@tomato.vn", Password = "Pass@123" };

        var loginToken = await svc.LoginAsync(loginRequest);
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
        var nearbyRestaurantsQuery = new NearbyRestaurantsQuery { Lat = 21.0285, Lng = 105.8542, Radius = "10" };

        var nearbyRes = await svc.GetNearbyRestaurantsAsync(nearbyRestaurantsQuery);
        nearbyRes.NearbyCount.Should().Be(1);
        nearbyRes.FallbackToAll.Should().BeFalse();
        nearbyRes.Restaurants[0].Name.Should().Be("Near");
        nearbyRes.Restaurants[0].EstimatedDeliveryTime.Should().NotBeNullOrWhiteSpace();
        var nearbyRestaurantsQuery2 = new NearbyRestaurantsQuery { Lat = 16.0544, Lng = 108.2022, Radius = "1" };

        var fallbackRes = await svc.GetNearbyRestaurantsAsync(nearbyRestaurantsQuery2);
        fallbackRes.NearbyCount.Should().Be(0);
        fallbackRes.FallbackToAll.Should().BeTrue();
        fallbackRes.Restaurants.Should().HaveCount(2);
    }

    [Fact]
    public async Task RestaurantService_GetCollectionsAndFilter_ShouldMatchThemesAndTags()
    {
        var repo = new Mock<IRestaurantRepository>();
        var cache = new Mock<ICacheService>();
        var audit = new Mock<IAuditLogRepository>();
        var storage = new Mock<IFileStorageService>();
        var geo = new NominatimGeoClient();

        repo.Setup(r => r.FindWithLocationFilterAsync(null, null, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Restaurant>
            {
                new()
                {
                    Id = 1,
                    Name = "Morning Pho",
                    Hours = "06:30-22:00",
                    ApprovalStatus = ApprovalStatuses.Approved,
                    Tags = "[\"Châu Á\",\"Ăn sáng\",\"Healthy\"]",
                    Foods = new List<Food> { new() { Id = 1, Name = "Phở Bò", Category = "Phở" } }
                },
                new()
                {
                    Id = 2,
                    Name = "Midnight Burger",
                    Hours = "10:00-01:30",
                    ApprovalStatus = ApprovalStatuses.Approved,
                    Tags = "[\"Châu Mỹ\",\"Ăn đêm\",\"Đồ ăn nhanh\"]",
                    Foods = new List<Food> { new() { Id = 2, Name = "Burger", Category = "Burger" } }
                }
            });

        var svc = new RestaurantService(repo.Object, geo, storage.Object, cache.Object, audit.Object);

        var collections = await svc.GetCollectionsAsync();
        collections.Should().HaveCount(4);
        collections.First(c => c.Key == "breakfast").RestaurantCount.Should().Be(1);
        collections.First(c => c.Key == "late-night").RestaurantCount.Should().Be(1);
        collections.First(c => c.Key == "healthy").RestaurantCount.Should().Be(1);
        collections.First(c => c.Key == "fast-food").RestaurantCount.Should().Be(1);
        var nearbyRestaurantsQuery = new NearbyRestaurantsQuery { Collection = "breakfast" };

        var breakfastOnly = await svc.GetNearbyRestaurantsAsync(nearbyRestaurantsQuery);
        breakfastOnly.Restaurants.Should().ContainSingle(r => r.Name == "Morning Pho");
        var nearbyRestaurantsQuery2 = new NearbyRestaurantsQuery { Collection = "late-night" };

        var lateNightOnly = await svc.GetNearbyRestaurantsAsync(nearbyRestaurantsQuery2);
        lateNightOnly.Restaurants.Should().ContainSingle(r => r.Name == "Midnight Burger");
    }

    [Fact]
    public async Task RestaurantService_GetHighlightsAsync_ShouldRankBestSellersTopRatedAndFeaturedWithFallback()
    {
        var repo = new Mock<IRestaurantRepository>();
        var cache = new Mock<ICacheService>();
        var audit = new Mock<IAuditLogRepository>();
        var storage = new Mock<IFileStorageService>();
        var geo = new NominatimGeoClient();
        var restaurant = new Restaurant { Id = 1, Name = "Test Bistro", ApprovalStatus = ApprovalStatuses.Approved };

        repo.Setup(r => r.FindByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(restaurant);
        var food = new Food { Id = 10, Name = "Top Rated Dish", Price = 100000, Category = "Main", RestaurantId = 1 };
        var food2 = new Food { Id = 11, Name = "Best Seller Dish", Price = 80000, Category = "Main", RestaurantId = 1 };
        var food3 = new Food { Id = 12, Name = "Fallback Dish", Price = 90000, Category = "Side", RestaurantId = 1 };

        repo.Setup(r => r.FindFoodsWithStatsByRestaurantIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RestaurantFoodStatRow>
            {
                new(food, SoldCount: 2, AverageRating: 5.0, ReviewCount: 4),
                new(food2, SoldCount: 15, AverageRating: 4.2, ReviewCount: 5),
                new(food3, SoldCount: 0, AverageRating: 0, ReviewCount: 0)
            });

        var svc = new RestaurantService(repo.Object, geo, storage.Object, cache.Object, audit.Object);

        var highlights = await svc.GetRestaurantHighlightsAsync(1);
        highlights.RestaurantId.Should().Be(1);
        highlights.BestSellers.First().Food.Id.Should().Be(11);
        highlights.BestSellers.First().SoldCount.Should().Be(15);
        highlights.TopRated.First().Food.Id.Should().Be(10);
        highlights.TopRated.First().AverageRating.Should().Be(5.0);
        highlights.BestSellers.Should().HaveCount(2);
        highlights.TopRated.Should().HaveCount(2);
        highlights.Featured.Should().HaveCount(3);
    }

    [Fact]
    public async Task FoodService_SmartFiltersAndSearchSuggestions_ShouldMatchIngredientsRestaurantsRatingsAndDeals()
    {
        var foodRepo = new Mock<IFoodRepository>();
        var restRepo = new Mock<IRestaurantRepository>();
        var flashSaleSvc = new Mock<IFlashSaleService>();
        var storage = new Mock<IFileStorageService>();
        var cache = new Mock<ICacheService>();
        var audit = new Mock<IAuditLogRepository>();

        var foods = new List<Food>
        {
            new()
            {
                Id = 1,
                Name = "Phở Bò Wagyu",
                Description = "Nước dùng ninh xương bò và thảo mộc",
                Price = 24,
                Category = "Châu Á",
                IsVegetarian = false,
                SpicyLevel = 1,
                DietaryTags = "[\"high-protein\"]",
                Allergens = "[\"beef\"]",
                StockQuantity = 20,
                IsAvailable = true,
                RestaurantId = 1,
                Restaurant = new Restaurant { Id = 1, Name = "Bistro Hà Nội", Rating = 4.8, DeliveryTime = "20-30 phút", IsOpen = true }
            },
            new()
            {
                Id = 2,
                Name = "Salad Nấm Hữu Cơ",
                Description = "Rau củ tươi và nấm shiitake",
                Price = 11,
                Category = "Healthy",
                IsVegetarian = true,
                SpicyLevel = 0,
                DietaryTags = "[\"vegan\",\"healthy\"]",
                Allergens = "[]",
                StockQuantity = 15,
                IsAvailable = true,
                RestaurantId = 2,
                Restaurant = new Restaurant { Id = 2, Name = "Green Bowl", Rating = 4.2, DeliveryTime = "35-45 phút", IsOpen = true }
            }
        };

        foodRepo.Setup(r => r.FindAllWithDetailsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(foods);
        foodRepo.Setup(r => r.FindFoodRatingSummariesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<int, (double AverageRating, int ReviewCount)>
            {
                [1] = (4.9, 12),
                [2] = (4.1, 4)
            });

        restRepo.Setup(r => r.FindWithLocationFilterAsync(null, null, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync([foods[0].Restaurant!, foods[1].Restaurant!]);

        var svc = new FoodService(foodRepo.Object, restRepo.Object, flashSaleSvc.Object, storage.Object, cache.Object, audit.Object);
        var foodQueryRequest = new FoodQueryRequest { Search = "Bistro" };

        // Search by restaurant name
        var byRest = await svc.GetFoodsAsync(foodQueryRequest);
        byRest.Items.Should().ContainSingle(f => f.Id == 1);
        var foodQueryRequest2 = new FoodQueryRequest
        {
            MinRating = 4.5,
            MaxDeliveryMinutes = 30,
            OnlyDeals = true
        };

        // Filter by rating, delivery time & deals
        var smartFiltered = await svc.GetFoodsAsync(foodQueryRequest2);
        smartFiltered.Items.Should().ContainSingle(f => f.Id == 1);
        var foodQueryRequest3 = new FoodQueryRequest
        {
            IsVegetarian = true,
            MaxPrice = 12
        };

        // Filter vegetarian + max price
        var vegFiltered = await svc.GetFoodsAsync(foodQueryRequest3);
        vegFiltered.Items.Should().ContainSingle(f => f.Id == 2);

        // Suggestions match dishes, restaurants, and ingredients
        var suggestions = await svc.GetSearchSuggestionsAsync("Bò", 8);
        suggestions.Dishes.Should().ContainSingle(d => d.Id == 1);
        suggestions.Ingredients.Should().Contain("Bò");

        var restSuggestions = await svc.GetSearchSuggestionsAsync("Green", 8);
        restSuggestions.Restaurants.Should().ContainSingle(r => r.Id == 2);
    }
}
