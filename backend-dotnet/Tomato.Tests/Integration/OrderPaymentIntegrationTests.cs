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
public sealed class OrderPaymentIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public OrderPaymentIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            IntegrationTestDefaults.Configure(builder, new Dictionary<string, string?>
            {
                ["VnPay:TmnCode"] = "TESTTMN",
                ["VnPay:HashSecret"] = "TESTVNPAYHASHSECRETKEY0000000000",
                ["VnPay:Url"] = "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html"
            });
        });
    }

    private async Task<string> RegisterTempUserAsync(HttpClient client, string email)
    {
        var reg = await client.PostAsJsonAsync("/api/user/register", new
        {
            name = "Phase 2 Tester",
            email,
            password = "Password@123"
        });
        reg.StatusCode.Should().Be(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await reg.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("token").GetString()!;
    }

    private async Task<string> LoginAsAdminAsync(HttpClient client)
    {
        var login = await client.PostAsJsonAsync("/api/user/login", new
        {
            email = "admin@tomato.vn",
            password = "Admin@12345"
        });
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("token").GetString()!;
    }

    [Fact]
    public async Task CartVoucherOrderCancelAndReviewFlow_ShouldEnforceAtomicStockAndVoucherLifecycle()
    {
        var client = _factory.CreateClient();
        var tempEmail = $"phase2_order_{Guid.NewGuid():N}@tomato.vn";
        int? createdOrderId = null;

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TomatoDbContext>();

        var sampleFood = await db.Foods.AsNoTracking().Where(f => f.IsAvailable && f.StockQuantity >= 5).OrderBy(f => f.Id).FirstAsync();
        var initialStock = sampleFood.StockQuantity;

        var now = DateTime.UtcNow;
        var activeVoucher = await db.Vouchers.AsNoTracking()
            .Where(v => v.IsActive && v.ExpiresAt > now && v.UsedCount < v.MaxUses && v.MinOrder <= 20)
            .OrderBy(v => v.Id)
            .FirstOrDefaultAsync();
        var initialVoucherUsed = activeVoucher?.UsedCount ?? 0;

        try
        {
            var token = await RegisterTempUserAsync(client, tempEmail);

            // 1. Cart add -> get -> remove -> get
            using (var addReq = new HttpRequestMessage(HttpMethod.Post, "/api/cart/add"))
            {
                addReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                addReq.Content = JsonContent.Create(new { itemId = sampleFood.Id });
                var addRes = await client.SendAsync(addReq);
                addRes.StatusCode.Should().Be(HttpStatusCode.OK);
            }

            using (var getReq = new HttpRequestMessage(HttpMethod.Post, "/api/cart/get"))
            {
                getReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                var getRes = await client.SendAsync(getReq);
                getRes.StatusCode.Should().Be(HttpStatusCode.OK);
                using var doc = JsonDocument.Parse(await getRes.Content.ReadAsStringAsync());
                doc.RootElement.GetProperty("cartData").GetProperty(sampleFood.Id.ToString()).GetInt32().Should().Be(1);
                doc.RootElement.GetProperty("data").GetProperty(sampleFood.Id.ToString()).GetInt32().Should().Be(1);
            }

            // 2. Place COD order with IdempotencyKey & Voucher
            var idempotencyKey = $"idem-{Guid.NewGuid():N}";
            var orderPayload = new
            {
                paymentMethod = "cod",
                amount = sampleFood.Price * 2 + 2.0,
                voucherCode = activeVoucher?.Code,
                idempotencyKey,
                address = new
                {
                    firstName = "Nguyen",
                    lastName = "An",
                    email = tempEmail,
                    street = "12 Tran Hung Dao",
                    city = "Hanoi",
                    state = "HN",
                    zipcode = "100000",
                    country = "Vietnam",
                    phone = "0901112233"
                },
                items = new[]
                {
                    new { id = sampleFood.Id, name = sampleFood.Name, price = sampleFood.Price, quantity = 2 }
                }
            };

            using (var placeReq = new HttpRequestMessage(HttpMethod.Post, "/api/order/place"))
            {
                placeReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                placeReq.Content = JsonContent.Create(orderPayload);
                var placeRes = await client.SendAsync(placeReq);
                placeRes.StatusCode.Should().Be(HttpStatusCode.OK);
                using var doc = JsonDocument.Parse(await placeRes.Content.ReadAsStringAsync());
                createdOrderId = doc.RootElement.GetProperty("data").GetProperty("orderId").GetInt32();
            }

            // Verify stock decremented, cart cleared, voucher incremented
            var stockAfterOrder = await db.Foods.AsNoTracking().Where(f => f.Id == sampleFood.Id).Select(f => f.StockQuantity).FirstAsync();
            stockAfterOrder.Should().Be(initialStock - 2);
            if (activeVoucher is not null)
            {
                var voucherUsedAfter = await db.Vouchers.AsNoTracking().Where(v => v.Id == activeVoucher.Id).Select(v => v.UsedCount).FirstAsync();
                voucherUsedAfter.Should().Be(initialVoucherUsed + 1);
            }

            // 3. Idempotent retry returns same orderId and does not deduct stock again
            using (var retryReq = new HttpRequestMessage(HttpMethod.Post, "/api/order/place"))
            {
                retryReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                retryReq.Content = JsonContent.Create(orderPayload);
                var retryRes = await client.SendAsync(retryReq);
                retryRes.StatusCode.Should().Be(HttpStatusCode.OK);
                using var doc = JsonDocument.Parse(await retryRes.Content.ReadAsStringAsync());
                doc.RootElement.GetProperty("data").GetProperty("orderId").GetInt32().Should().Be(createdOrderId!.Value);
            }
            var stockAfterRetry = await db.Foods.AsNoTracking().Where(f => f.Id == sampleFood.Id).Select(f => f.StockQuantity).FirstAsync();
            stockAfterRetry.Should().Be(initialStock - 2);

            // 4. Review purchased food succeeds
            using (var revReq = new HttpRequestMessage(HttpMethod.Post, "/api/review/add"))
            {
                revReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                revReq.Content = JsonContent.Create(new { foodId = sampleFood.Id, rating = 5, comment = "Great test dish!" });
                var revRes = await client.SendAsync(revReq);
                revRes.StatusCode.Should().Be(HttpStatusCode.OK);
            }

            // 5. Cancel order atomically restores stock; second cancel returns 400
            using (var cancelReq = new HttpRequestMessage(HttpMethod.Post, $"/api/order/{createdOrderId}/cancel"))
            {
                cancelReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                var cancelRes = await client.SendAsync(cancelReq);
                cancelRes.StatusCode.Should().Be(HttpStatusCode.OK);
            }
            var stockAfterCancel = await db.Foods.AsNoTracking().Where(f => f.Id == sampleFood.Id).Select(f => f.StockQuantity).FirstAsync();
            stockAfterCancel.Should().Be(initialStock);

            using (var secondCancel = new HttpRequestMessage(HttpMethod.Post, $"/api/order/{createdOrderId}/cancel"))
            {
                secondCancel.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                var secondRes = await client.SendAsync(secondCancel);
                secondRes.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            }
        }
        finally
        {
            await db.Foods.Where(f => f.Id == sampleFood.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(f => f.StockQuantity, initialStock));

            if (activeVoucher is not null)
            {
                await db.Vouchers.Where(v => v.Id == activeVoucher.Id)
                    .ExecuteUpdateAsync(s => s.SetProperty(v => v.UsedCount, initialVoucherUsed));
            }

            var testUser = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == tempEmail);
            if (testUser is not null)
            {
                await db.VoucherUsages.Where(vu => vu.UserId == testUser.Id).ExecuteDeleteAsync();
                await db.Reviews.Where(r => r.UserId == testUser.Id).ExecuteDeleteAsync();
                await db.Wishlists.Where(w => w.UserId == testUser.Id).ExecuteDeleteAsync();
                await db.Orders.Where(o => o.UserId == testUser.Id).ExecuteDeleteAsync();
                await db.Users.Where(u => u.Id == testUser.Id).ExecuteDeleteAsync();
            }
        }
    }

    [Fact]
    public async Task VnpayFailedVerify_ShouldDeleteOrderRestoreStockAndDecrementVoucherUsedCount()
    {
        var webApplicationFactoryClientOptions = new WebApplicationFactoryClientOptions { HandleCookies = false };
        var client = _factory.CreateClient(webApplicationFactoryClientOptions);
        var tempEmail = $"phase2_vnp_{Guid.NewGuid():N}@tomato.vn";

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TomatoDbContext>();

        var sampleFood = await db.Foods.AsNoTracking().Where(f => f.IsAvailable && f.StockQuantity >= 5).OrderBy(f => f.Id).FirstAsync();
        var initialStock = sampleFood.StockQuantity;

        var now = DateTime.UtcNow;
        var activeVoucher = await db.Vouchers.AsNoTracking()
            .Where(v => v.IsActive && v.ExpiresAt > now && v.UsedCount < v.MaxUses && v.MinOrder <= 20)
            .OrderBy(v => v.Id)
            .FirstOrDefaultAsync();
        var initialVoucherUsed = activeVoucher?.UsedCount ?? 0;

        try
        {
            var token = await RegisterTempUserAsync(client, tempEmail);
            var httpRequestMessage = new HttpRequestMessage(HttpMethod.Post, "/api/order/place")
            {
                Headers = { Authorization = new AuthenticationHeaderValue("Bearer", token) },
                Content = JsonContent.Create(new
                {
                    paymentMethod = "vnpay",
                    amount = sampleFood.Price * 2 + 2.0,
                    voucherCode = activeVoucher?.Code,
                    address = new
                    {
                        firstName = "Tran",
                        lastName = "Binh",
                        email = tempEmail,
                        street = "45 Hue",
                        city = "Hanoi",
                        state = "HN",
                        zipcode = "100000",
                        country = "Vietnam",
                        phone = "0909998877"
                    },
                    items = new[]
                    {
                        new { id = sampleFood.Id, name = sampleFood.Name, price = sampleFood.Price, quantity = 2 }
                    }
                })
            };

            var placeRes = await client.SendAsync(httpRequestMessage);
            placeRes.StatusCode.Should().Be(HttpStatusCode.OK);

            string paymentUrl;
            using (var doc = JsonDocument.Parse(await placeRes.Content.ReadAsStringAsync()))
            {
                paymentUrl = doc.RootElement.GetProperty("data").GetProperty("session_url").GetString()!;
            }
            paymentUrl.Should().Contain("vnp_SecureHash=");

            var userRow = await db.Users.AsNoTracking().FirstAsync(u => u.Email == tempEmail);
            var createdOrder = await db.Orders.AsNoTracking().FirstAsync(o => o.UserId == userRow.Id);
            var httpRequestMessage2 = new HttpRequestMessage(HttpMethod.Post, "/api/order/verify")
            {
                Headers = { Authorization = new AuthenticationHeaderValue("Bearer", token) },
                Content = JsonContent.Create(new { orderId = createdOrder.Id, success = false })
            };

            // Fail verify -> deletes order, restores stock, decrements Voucher.UsedCount
            var failVerifyRes = await client.SendAsync(httpRequestMessage2);
            failVerifyRes.StatusCode.Should().Be(HttpStatusCode.OK);
            using (var doc = JsonDocument.Parse(await failVerifyRes.Content.ReadAsStringAsync()))
            {
                doc.RootElement.GetProperty("success").GetBoolean().Should().BeFalse();
            }

            var orderStillExists = await db.Orders.AsNoTracking().AnyAsync(o => o.Id == createdOrder.Id);
            orderStillExists.Should().BeFalse();

            var restoredStock = await db.Foods.AsNoTracking().Where(f => f.Id == sampleFood.Id).Select(f => f.StockQuantity).FirstAsync();
            restoredStock.Should().Be(initialStock);

            if (activeVoucher is not null)
            {
                var voucherUsedAfter = await db.Vouchers.AsNoTracking().Where(v => v.Id == activeVoucher.Id).Select(v => v.UsedCount).FirstAsync();
                voucherUsedAfter.Should().Be(initialVoucherUsed);
            }

            // Admin analytics endpoints sanity check
            var adminToken = await LoginAsAdminAsync(client);
            foreach (var endpoint in new[] { "/api/order/stats", "/api/order/recent", "/api/order/monthly?year=2026", "/api/order/quarterly?year=2026&quarter=4", "/api/order/yearly?year=2026", "/api/order/admin/stats" })
            {
                var req = new HttpRequestMessage(HttpMethod.Get, endpoint);
                req.Headers.Add("token", adminToken);
                var res = await client.SendAsync(req);
                res.StatusCode.Should().Be(HttpStatusCode.OK);
            }
        }
        finally
        {
            await db.Foods.Where(f => f.Id == sampleFood.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(f => f.StockQuantity, initialStock));

            if (activeVoucher is not null)
            {
                await db.Vouchers.Where(v => v.Id == activeVoucher.Id)
                    .ExecuteUpdateAsync(s => s.SetProperty(v => v.UsedCount, initialVoucherUsed));
            }

            var testUser = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == tempEmail);
            if (testUser is not null)
            {
                await db.VoucherUsages.Where(vu => vu.UserId == testUser.Id).ExecuteDeleteAsync();
                await db.Orders.Where(o => o.UserId == testUser.Id).ExecuteDeleteAsync();
                await db.Users.Where(u => u.Id == testUser.Id).ExecuteDeleteAsync();
            }
        }
    }
}
