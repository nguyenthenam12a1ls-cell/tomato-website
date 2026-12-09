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
public sealed class AiAndParityIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public AiAndParityIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            IntegrationTestDefaults.Configure(builder);
        });
    }

    [Fact]
    public async Task ChatAndRecommendations_ShouldWorkEndToEndAgainstLiveTestDb()
    {
        var webApplicationFactoryClientOptions = new WebApplicationFactoryClientOptions { HandleCookies = false };
        var client = _factory.CreateClient(webApplicationFactoryClientOptions);
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var tempEmail = $"phase5_rec_{suffix}@tomato.vn";

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TomatoDbContext>();

        try
        {
            // 1. Chatbot fallback test
            var badChat = await client.PostAsJsonAsync("/api/chat/ask", new { message = "" });
            badChat.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            var chatRes = await client.PostAsJsonAsync("/api/chat/ask", new { message = "Thanh toán VNPay được không?" });
            chatRes.StatusCode.Should().Be(HttpStatusCode.OK);
            using (var doc = JsonDocument.Parse(await chatRes.Content.ReadAsStringAsync()))
            {
                doc.RootElement.GetProperty("data").GetProperty("reply").GetString().Should().NotBeNullOrWhiteSpace();
            }

            // 2. Recommendation & Taste Preferences
            var reg = await client.PostAsJsonAsync("/api/user/register", new { name = "P5 Tester", email = tempEmail, password = "Password@123" });
            using var regDoc = JsonDocument.Parse(await reg.Content.ReadAsStringAsync());
            var token = regDoc.RootElement.GetProperty("token").GetString()!;

            using (var getPrefReq = new HttpRequestMessage(HttpMethod.Get, "/api/recommendations/preferences"))
            {
                getPrefReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                (await client.SendAsync(getPrefReq)).StatusCode.Should().Be(HttpStatusCode.OK);
            }

            using (var putPrefReq = new HttpRequestMessage(HttpMethod.Put, "/api/recommendations/preferences"))
            {
                putPrefReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                putPrefReq.Content = JsonContent.Create(new
                {
                    spicyTolerance = 1,
                    isVegetarian = false,
                    allergens = new[] { "peanut" },
                    preferredDiets = new[] { "high-protein" }
                });
                (await client.SendAsync(putPrefReq)).StatusCode.Should().Be(HttpStatusCode.OK);
            }

            using (var getRecsReq = new HttpRequestMessage(HttpMethod.Get, "/api/recommendations"))
            {
                getRecsReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                var recsRes = await client.SendAsync(getRecsReq);
                recsRes.StatusCode.Should().Be(HttpStatusCode.OK);
                using var doc = JsonDocument.Parse(await recsRes.Content.ReadAsStringAsync());
                doc.RootElement.GetProperty("data").ValueKind.Should().Be(JsonValueKind.Array);
            }
        }
        finally
        {
            var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == tempEmail);
            if (user is not null)
            {
                await db.UserTastePreferences.Where(p => p.UserId == user.Id).ExecuteDeleteAsync();
                await db.Users.Where(u => u.Id == user.Id).ExecuteDeleteAsync();
            }
        }
    }

    [Fact]
    public async Task OpenApiSpec_ShouldExposeAllMigratedModuleRoutes()
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync("/api-docs/v1/swagger.json");
        res.StatusCode.Should().Be(HttpStatusCode.OK);

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var paths = doc.RootElement.GetProperty("paths").EnumerateObject().Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var criticalRoutes = new[]
        {
            "/",
            "/api/health/db",
            "/api/user/register",
            "/api/user/login",
            "/api/user/logout",
            "/api/user/profile",
            "/api/user/update",
            "/api/user/auth/google",
            "/api/user/auth/google/callback",
            "/api/user/forgot-password",
            "/api/user/reset-password/{token}",
            "/api/user/change-password",
            "/api/food/list",
            "/api/food/add",
            "/api/food/update",
            "/api/food/remove",
            "/api/food/get/{foodId}",
            "/api/categories",
            "/api/categories/seed",
            "/api/restaurant/list",
            "/api/restaurant/nearby",
            "/api/restaurant/apply",
            "/api/flashsale/list",
            "/api/flashsale/rotate",
            "/api/cart/add",
            "/api/cart/get",
            "/api/cart/remove",
            "/api/voucher/apply",
            "/api/voucher/list",
            "/api/order/place",
            "/api/order/verify",
            "/api/order/vnpay_return",
            "/api/order/vnpay_ipn",
            "/api/order/webhook/stripe",
            "/api/order/userorders",
            "/api/order/{id}/cancel",
            "/api/wishlist/toggle",
            "/api/wishlist/my",
            "/api/review/add",
            "/api/review/food/{foodId}",
            "/api/merchant/restaurant",
            "/api/merchant/foods",
            "/api/merchant/orders",
            "/api/merchant/analytics",
            "/api/merchant/reviews",
            "/api/admin/users",
            "/api/admin/restaurants",
            "/api/admin/orders",
            "/api/admin/payments",
            "/api/admin/reviews",
            "/api/admin/tickets",
            "/api/admin/analytics",
            "/api/admin/media",
            "/api/admin/audit-logs",
            "/api/banners",
            "/api/campaigns/active",
            "/api/cms/pages",
            "/api/cms/sections",
            "/api/cms/faqs",
            "/api/settings/public",
            "/api/tickets/contact",
            "/api/recommendations",
            "/api/recommendations/preferences",
            "/api/chat/ask"
        };

        foreach (var route in criticalRoutes)
        {
            paths.Should().Contain(route, $"because route '{route}' is part of the Tomato API contract");
        }
    }
}
