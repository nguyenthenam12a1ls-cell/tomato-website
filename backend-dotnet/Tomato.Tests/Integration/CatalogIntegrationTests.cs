using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Tests.Integration;

[Collection("LivePostgresIntegration")]
public sealed class CatalogIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public CatalogIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            IntegrationTestDefaults.Configure(builder);
        });
    }

    private async Task<string> LoginAsAdminAsync(HttpClient client)
    {
        var loginRes = await client.PostAsJsonAsync("/api/user/login", new
        {
            email = "admin@tomato.vn",
            password = "Admin@12345"
        });
        loginRes.StatusCode.Should().Be(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await loginRes.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        root.GetProperty("success").GetBoolean().Should().BeTrue();
        var token = root.GetProperty("token").GetString();
        var data = root.GetProperty("data").GetString();
        token.Should().NotBeNullOrWhiteSpace();
        data.Should().Be(token);
        return token!;
    }

    [Fact]
    public async Task PublicCatalogEndpoints_ShouldMatchNodeContractsAgainstLiveTestDb()
    {
        var client = _factory.CreateClient();

        // 1. Categories
        var catRes = await client.GetAsync("/api/categories");
        catRes.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var doc = JsonDocument.Parse(await catRes.Content.ReadAsStringAsync()))
        {
            doc.RootElement.GetProperty("success").GetBoolean().Should().BeTrue();
            doc.RootElement.GetProperty("data").GetArrayLength().Should().BeGreaterThanOrEqualTo(8);
        }

        // 2. Foods full + paginated
        var foodRes = await client.GetAsync("/api/food/list");
        foodRes.StatusCode.Should().Be(HttpStatusCode.OK);
        int firstFoodId;
        using (var doc = JsonDocument.Parse(await foodRes.Content.ReadAsStringAsync()))
        {
            doc.RootElement.GetProperty("success").GetBoolean().Should().BeTrue();
            var arr = doc.RootElement.GetProperty("data");
            arr.GetArrayLength().Should().Be(63);
            var first = arr[0];
            firstFoodId = first.GetProperty("id").GetInt32();
            first.TryGetProperty("dietaryTags", out var tags).Should().BeTrue();
            tags.ValueKind.Should().Be(JsonValueKind.Array);
            first.TryGetProperty("effectivePrice", out _).Should().BeTrue();
            first.TryGetProperty("discountPercent", out _).Should().BeTrue();
            first.TryGetProperty("averageRating", out _).Should().BeTrue();
            first.TryGetProperty("reviewCount", out _).Should().BeTrue();
            first.TryGetProperty("estimatedDeliveryMinutes", out var etaMin).Should().BeTrue();
            etaMin.GetInt32().Should().BeGreaterThan(0);
        }

        var suggestionsRes = await client.GetAsync("/api/food/suggestions?q=Pho&limit=6");
        suggestionsRes.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var doc = JsonDocument.Parse(await suggestionsRes.Content.ReadAsStringAsync()))
        {
            var data = doc.RootElement.GetProperty("data");
            data.TryGetProperty("dishes", out _).Should().BeTrue();
            data.TryGetProperty("restaurants", out _).Should().BeTrue();
            data.TryGetProperty("ingredients", out _).Should().BeTrue();
        }

        var smartRes = await client.GetAsync("/api/food/list?minPrice=10&maxPrice=30&isVegetarian=true&sortBy=price_asc");
        smartRes.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var doc = JsonDocument.Parse(await smartRes.Content.ReadAsStringAsync()))
        {
            var data = doc.RootElement.GetProperty("data");
            data.GetArrayLength().Should().BeGreaterThan(0);
            data.EnumerateArray().All(x => x.GetProperty("isVegetarian").GetBoolean()).Should().BeTrue();
        }

        var pagedRes = await client.GetAsync("/api/food/list?category=Salad&page=1&limit=5");
        pagedRes.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var doc = JsonDocument.Parse(await pagedRes.Content.ReadAsStringAsync()))
        {
            doc.RootElement.GetProperty("data").GetArrayLength().Should().BeLessThanOrEqualTo(5);
            doc.RootElement.GetProperty("pagination").GetProperty("limit").GetInt32().Should().Be(5);
        }

        var detailRes = await client.GetAsync($"/api/food/get/{firstFoodId}");
        detailRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var badFoodIdRes = await client.GetAsync("/api/food/get/abc");
        badFoodIdRes.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // 3. Restaurants & Nearby
        var restRes = await client.GetAsync("/api/restaurant/list");
        restRes.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var doc = JsonDocument.Parse(await restRes.Content.ReadAsStringAsync()))
        {
            var data = doc.RootElement.GetProperty("data");
            data.GetArrayLength().Should().BeGreaterThanOrEqualTo(8);
            data[0].TryGetProperty("_count", out _).Should().BeTrue();
        }

        var nearbyRes = await client.GetAsync("/api/restaurant/nearby?lat=21.0285&lng=105.8542&radius=10");
        nearbyRes.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var doc = JsonDocument.Parse(await nearbyRes.Content.ReadAsStringAsync()))
        {
            var data = doc.RootElement.GetProperty("data");
            data.TryGetProperty("restaurants", out _).Should().BeTrue();
            data.TryGetProperty("allRestaurants", out _).Should().BeTrue();
            data.TryGetProperty("totalCount", out var totalCount).Should().BeTrue();
            totalCount.GetInt32().Should().BeGreaterThanOrEqualTo(8);
        }

        // 3b. Restaurant Collections & Highlights
        var colRes = await client.GetAsync("/api/restaurant/collections");
        colRes.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var doc = JsonDocument.Parse(await colRes.Content.ReadAsStringAsync()))
        {
            var data = doc.RootElement.GetProperty("data");
            data.GetArrayLength().Should().Be(4);
            var keys = data.EnumerateArray().Select(x => x.GetProperty("key").GetString()).ToList();
            keys.Should().Contain(["breakfast", "late-night", "healthy", "fast-food"]);
            data.EnumerateArray().All(x => x.GetProperty("restaurantCount").GetInt32() > 0).Should().BeTrue();
        }

        var colFilterRes = await client.GetAsync("/api/restaurant/nearby?collection=breakfast");
        colFilterRes.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var doc = JsonDocument.Parse(await colFilterRes.Content.ReadAsStringAsync()))
        {
            var data = doc.RootElement.GetProperty("data");
            data.GetProperty("restaurants").GetArrayLength().Should().BeGreaterThan(0);
        }

        var hlRes = await client.GetAsync("/api/restaurant/1/highlights");
        hlRes.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var doc = JsonDocument.Parse(await hlRes.Content.ReadAsStringAsync()))
        {
            var data = doc.RootElement.GetProperty("data");
            data.GetProperty("restaurantId").GetInt32().Should().Be(1);
            data.GetProperty("bestSellers").ValueKind.Should().Be(JsonValueKind.Array);
            data.GetProperty("topRated").ValueKind.Should().Be(JsonValueKind.Array);
            data.GetProperty("featured").GetArrayLength().Should().BeGreaterThan(0);
        }

        var missingHlRes = await client.GetAsync("/api/restaurant/999999/highlights");
        missingHlRes.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // 4. Active Flash Sales
        var fsRes = await client.GetAsync("/api/flashsale/list");
        fsRes.StatusCode.Should().Be(HttpStatusCode.OK);
        using (var doc = JsonDocument.Parse(await fsRes.Content.ReadAsStringAsync()))
        {
            var data = doc.RootElement.GetProperty("data");
            data.GetArrayLength().Should().BeGreaterThan(0);
            data[0].TryGetProperty("food", out _).Should().BeTrue();
        }
    }

    [Fact]
    public async Task AuthAndRbac_ShouldSupportAll3TokenSourcesAndBlockNormalUserOnAdminEndpoints()
    {
        var webApplicationFactoryClientOptions = new WebApplicationFactoryClientOptions { HandleCookies = false };
        var client = _factory.CreateClient(webApplicationFactoryClientOptions);
        var adminToken = await LoginAsAdminAsync(client);

        // 1. Custom "token" header
        using (var req = new HttpRequestMessage(HttpMethod.Get, "/api/user/profile"))
        {
            req.Headers.Add("token", adminToken);
            var res = await client.SendAsync(req);
            res.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        // 2. Authorization Bearer header
        using (var req = new HttpRequestMessage(HttpMethod.Get, "/api/user/profile"))
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
            var res = await client.SendAsync(req);
            res.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        // 3. Admin check endpoint
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/user/getadmin"))
        {
            req.Headers.Add("token", adminToken);
            var res = await client.SendAsync(req);
            res.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        // 4. Register temporary user -> verify profile + update profile + change password + 403 on admin endpoint -> cleanup
        var tempEmail = $"phase1_test_{Guid.NewGuid():N}@tomato.vn";
        try
        {
            var regRes = await client.PostAsJsonAsync("/api/user/register", new
            {
                name = "Phase 1 Tester",
                email = tempEmail,
                password = "Password@123"
            });
            regRes.StatusCode.Should().Be(HttpStatusCode.OK);
            using var regDoc = JsonDocument.Parse(await regRes.Content.ReadAsStringAsync());
            var userToken = regDoc.RootElement.GetProperty("token").GetString()!;

            // Normal user denied on admin route
            using (var adminReq = new HttpRequestMessage(HttpMethod.Post, "/api/user/getadmin"))
            {
                adminReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", userToken);
                var forbidden = await client.SendAsync(adminReq);
                forbidden.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            }

            // Update profile multipart without avatar
            using var form = new MultipartFormDataContent();
            var stringContent = new StringContent("Updated Tester");
            form.Add(stringContent, "name");
            var stringContent2 = new StringContent("Ha Noi");
            form.Add(stringContent2, "province");
            using (var updReq = new HttpRequestMessage(HttpMethod.Put, "/api/user/update"))
            {
                updReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", userToken);
                updReq.Content = form;
                var updRes = await client.SendAsync(updReq);
                updRes.StatusCode.Should().Be(HttpStatusCode.OK);
            }

            // Change password
            using (var cpReq = new HttpRequestMessage(HttpMethod.Post, "/api/user/change-password"))
            {
                cpReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", userToken);
                cpReq.Content = JsonContent.Create(new { currentPassword = "Password@123", newPassword = "NewPassword@456" });
                var cpRes = await client.SendAsync(cpReq);
                cpRes.StatusCode.Should().Be(HttpStatusCode.OK);
            }
        }
        finally
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<TomatoDbContext>();
            await db.Users.Where(u => u.Email == tempEmail).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task AdminFoodCrudMultipart_ShouldCreateUpdateRemoveAndCleanup()
    {
        var client = _factory.CreateClient();
        var adminToken = await LoginAsAdminAsync(client);
        int? createdFoodId = null;

        try
        {
            using var addForm = new MultipartFormDataContent();
            var stringContent = new StringContent("Test Bun Cha Phase1");
            addForm.Add(stringContent, "name");
            var stringContent2 = new StringContent("Test description");
            addForm.Add(stringContent2, "description");
            var stringContent3 = new StringContent("12.5");
            addForm.Add(stringContent3, "price");
            var stringContent4 = new StringContent("Noodles");
            addForm.Add(stringContent4, "category");
            var fakeImage = new ByteArrayContent([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
            fakeImage.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            addForm.Add(fakeImage, "image", "test-food.png");

            using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/food/add"))
            {
                req.Headers.Add("token", adminToken);
                req.Content = addForm;
                var res = await client.SendAsync(req);
                res.StatusCode.Should().Be(HttpStatusCode.OK);
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                createdFoodId = doc.RootElement.GetProperty("data").GetProperty("id").GetInt32();
            }

            // Update food
            using var updForm = new MultipartFormDataContent();
            var stringContent5 = new StringContent(createdFoodId.Value.ToString());
            updForm.Add(stringContent5, "id");
            var stringContent6 = new StringContent("Test Bun Cha Updated");
            updForm.Add(stringContent6, "name");
            var stringContent7 = new StringContent("15.0");
            updForm.Add(stringContent7, "price");
            using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/food/update"))
            {
                req.Headers.Add("token", adminToken);
                req.Content = updForm;
                var res = await client.SendAsync(req);
                res.StatusCode.Should().Be(HttpStatusCode.OK);
            }

            // Remove food
            using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/food/remove"))
            {
                req.Headers.Add("token", adminToken);
                req.Content = JsonContent.Create(new { id = createdFoodId.Value });
                var res = await client.SendAsync(req);
                res.StatusCode.Should().Be(HttpStatusCode.OK);
                createdFoodId = null;
            }
        }
        finally
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<TomatoDbContext>();
            if (createdFoodId.HasValue)
            {
                await db.Foods.Where(f => f.Id == createdFoodId.Value).ExecuteDeleteAsync();
            }
            await db.AuditLogs
                .Where(a => a.Entity == "Food" && (a.Action == "FOOD_CREATE" || a.Action == "FOOD_UPDATE" || a.Action == "FOOD_DELETE"))
                .ExecuteDeleteAsync();
        }
    }
}
