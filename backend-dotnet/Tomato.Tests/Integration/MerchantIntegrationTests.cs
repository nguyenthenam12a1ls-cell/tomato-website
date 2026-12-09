using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Tomato.Application.Interfaces.ExternalServices;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Tests.Integration;

[Collection("LivePostgresIntegration")]
public sealed class MerchantIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public MerchantIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            IntegrationTestDefaults.Configure(builder);
        });
    }

    [Fact]
    public async Task MerchantPortal11Endpoints_ShouldSupportOwnOperationsAndBlockCrossTenantIdor()
    {
        var webApplicationFactoryClientOptions = new WebApplicationFactoryClientOptions { HandleCookies = false };
        var client = _factory.CreateClient(webApplicationFactoryClientOptions);
        var suffix = Guid.NewGuid().ToString("N")[..8];

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TomatoDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var now = DateTime.UtcNow;

        User? merchantA = null;
        User? merchantB = null;
        User? orphanMerchant = null;
        Restaurant? restA = null;
        Restaurant? restB = null;
        Food? foodB = null;
        Order? orderB = null;
        int? createdFoodId = null;

        try
        {
            merchantA = new User { Name = "Merchant A", Email = $"merch_a_{suffix}@tomato.vn", Password = hasher.Hash("Pass@123"), Role = UserRoles.Merchant, Status = UserStatuses.Active, CreatedAt = now, UpdatedAt = now };
            merchantB = new User { Name = "Merchant B", Email = $"merch_b_{suffix}@tomato.vn", Password = hasher.Hash("Pass@123"), Role = UserRoles.Merchant, Status = UserStatuses.Active, CreatedAt = now, UpdatedAt = now };
            orphanMerchant = new User { Name = "Orphan Merch", Email = $"merch_orphan_{suffix}@tomato.vn", Password = hasher.Hash("Pass@123"), Role = UserRoles.Merchant, Status = UserStatuses.Active, CreatedAt = now, UpdatedAt = now };
            await db.Users.AddRangeAsync(merchantA, merchantB, orphanMerchant);
            await db.SaveChangesAsync();

            restA = new Restaurant { Name = $"Rest A {suffix}", Description = "Desc A", Address = "1 Le Loi", ApprovalStatus = ApprovalStatuses.Approved, IsOpen = true, OwnerId = merchantA.Id, CreatedAt = now, UpdatedAt = now };
            restB = new Restaurant { Name = $"Rest B {suffix}", Description = "Desc B", Address = "2 Hai Ba Trung", ApprovalStatus = ApprovalStatuses.Approved, IsOpen = true, OwnerId = merchantB.Id, CreatedAt = now, UpdatedAt = now };
            await db.Restaurants.AddRangeAsync(restA, restB);
            await db.SaveChangesAsync();

            foodB = new Food { Name = $"Food B {suffix}", Description = "Dish B", Price = 15, Category = "Salad", Image = "world_pho-bo.jpg", RestaurantId = restB.Id, StockQuantity = 20, IsAvailable = true, CreatedAt = now, UpdatedAt = now };
            await db.Foods.AddAsync(foodB);
            await db.SaveChangesAsync();

            orderB = new Order { UserId = merchantB.Id, RestaurantId = restB.Id, Amount = 15, OriginalAmount = 15, Status = OrderStatuses.Processing, PaymentMethod = PaymentMethods.Cod, PaymentStatus = PaymentStatuses.Pending, FirstName = "B", LastName = "Cust", Email = "b@test.vn", CreatedAt = now, UpdatedAt = now };
            await db.Orders.AddAsync(orderB);
            await db.SaveChangesAsync();

            // Login Merchant A & Orphan Merchant
            async Task<string> LoginAsync(string email)
            {
                var r = await client.PostAsJsonAsync("/api/user/login", new { email, password = "Pass@123" });
                r.StatusCode.Should().Be(HttpStatusCode.OK);
                using var doc = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
                return doc.RootElement.GetProperty("token").GetString()!;
            }

            var tokenA = await LoginAsync(merchantA.Email);
            var tokenOrphan = await LoginAsync(orphanMerchant.Email);

            // 1. Merchant without restaurant gets 403
            using (var req = new HttpRequestMessage(HttpMethod.Get, "/api/merchant/restaurant"))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenOrphan);
                (await client.SendAsync(req)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            }

            // 2. Get & Update Restaurant A
            using (var req = new HttpRequestMessage(HttpMethod.Get, "/api/merchant/restaurant"))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);
                var res = await client.SendAsync(req);
                res.StatusCode.Should().Be(HttpStatusCode.OK);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                doc.RootElement.GetProperty("data").GetProperty("restaurant").GetProperty("id").GetInt32().Should().Be(restA.Id);
            }

            using (var form = new MultipartFormDataContent())
            {
                var stringContent = new StringContent("09:00-23:00");
                form.Add(stringContent, "hours");
                var stringContent2 = new StringContent("true");
                form.Add(stringContent2, "isOpen");
                using var req = new HttpRequestMessage(HttpMethod.Put, "/api/merchant/restaurant");
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);
                req.Content = form;
                (await client.SendAsync(req)).StatusCode.Should().Be(HttpStatusCode.OK);
            }

            // 3. Create, List, Update, Inventory on Food A
            using (var form = new MultipartFormDataContent())
            {
                var stringContent = new StringContent($"Dish A {suffix}");
                form.Add(stringContent, "name");
                var stringContent2 = new StringContent("Delicious A");
                form.Add(stringContent2, "description");
                var stringContent3 = new StringContent("11.5");
                form.Add(stringContent3, "price");
                var stringContent4 = new StringContent("Noodles");
                form.Add(stringContent4, "category");
                var img = new ByteArrayContent([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
                img.Headers.ContentType = new MediaTypeHeaderValue("image/png");
                form.Add(img, "image", "merch-food.png");

                using var req = new HttpRequestMessage(HttpMethod.Post, "/api/merchant/foods");
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);
                req.Content = form;
                var res = await client.SendAsync(req);
                res.StatusCode.Should().Be(HttpStatusCode.Created);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                createdFoodId = doc.RootElement.GetProperty("data").GetProperty("id").GetInt32();
            }

            using (var req = new HttpRequestMessage(HttpMethod.Get, "/api/merchant/foods"))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);
                var res = await client.SendAsync(req);
                res.StatusCode.Should().Be(HttpStatusCode.OK);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                doc.RootElement.GetProperty("data")[0].TryGetProperty("_count", out _).Should().BeTrue();
            }

            using (var req = new HttpRequestMessage(HttpMethod.Patch, $"/api/merchant/foods/{createdFoodId}/inventory"))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);
                req.Content = JsonContent.Create(new { stockQuantity = 42, isAvailable = true });
                var res = await client.SendAsync(req);
                res.StatusCode.Should().Be(HttpStatusCode.OK);
            }

            // 4. Orders, Analytics & Reviews endpoints
            foreach (var getPath in new[] { "/api/merchant/orders?page=1&limit=10", "/api/merchant/analytics?year=2026", "/api/merchant/reviews?page=1&limit=10" })
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, getPath);
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);
                (await client.SendAsync(req)).StatusCode.Should().Be(HttpStatusCode.OK);
            }

            // 5. Cross-tenant IDOR checks -> Merchant A blocked with 403 on Merchant B resources
            using (var req = new HttpRequestMessage(HttpMethod.Patch, $"/api/merchant/foods/{foodB.Id}/inventory"))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);
                req.Content = JsonContent.Create(new { stockQuantity = 0 });
                (await client.SendAsync(req)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            }

            using (var req = new HttpRequestMessage(HttpMethod.Delete, $"/api/merchant/foods/{foodB.Id}"))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);
                (await client.SendAsync(req)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            }

            using (var req = new HttpRequestMessage(HttpMethod.Patch, $"/api/merchant/orders/{orderB.Id}/status"))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);
                req.Content = JsonContent.Create(new { status = OrderStatuses.Delivered });
                (await client.SendAsync(req)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            }

            // 6. Delete own Food A cleanly
            using (var req = new HttpRequestMessage(HttpMethod.Delete, $"/api/merchant/foods/{createdFoodId}"))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);
                (await client.SendAsync(req)).StatusCode.Should().Be(HttpStatusCode.OK);
                createdFoodId = null;
            }
        }
        finally
        {
            if (createdFoodId.HasValue)
            {
                await db.Foods.Where(f => f.Id == createdFoodId.Value).ExecuteDeleteAsync();
            }
            if (foodB is not null)
            {
                await db.Foods.Where(f => f.Id == foodB.Id).ExecuteDeleteAsync();
            }
            if (orderB is not null)
            {
                await db.Orders.Where(o => o.Id == orderB.Id).ExecuteDeleteAsync();
            }
            if (restA is not null)
            {
                await db.Restaurants.Where(r => r.Id == restA.Id).ExecuteDeleteAsync();
            }
            if (restB is not null)
            {
                await db.Restaurants.Where(r => r.Id == restB.Id).ExecuteDeleteAsync();
            }

            var userIds = new[] { merchantA?.Id, merchantB?.Id, orphanMerchant?.Id }.Where(id => id.HasValue).Select(id => id!.Value).ToList();
            if (userIds.Count > 0)
            {
                await db.AuditLogs.Where(a => a.ActorId.HasValue && userIds.Contains(a.ActorId.Value)).ExecuteDeleteAsync();
                await db.Users.Where(u => userIds.Contains(u.Id)).ExecuteDeleteAsync();
            }
        }
    }
}
