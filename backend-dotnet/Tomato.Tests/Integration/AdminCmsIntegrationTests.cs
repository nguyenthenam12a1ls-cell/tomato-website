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
public sealed class AdminCmsIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public AdminCmsIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            IntegrationTestDefaults.Configure(builder);
        });
    }

    private async Task<string> LoginAsAdminAsync(HttpClient client)
    {
        var res = await client.PostAsJsonAsync("/api/user/login", new
        {
            email = "admin@tomato.vn",
            password = "Admin@12345"
        });
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("token").GetString()!;
    }

    [Fact]
    public async Task PublicCmsBannerCampaignSettingsAndAdminReadEndpoints_ShouldReturn200AndEnforceRbac()
    {
        var webApplicationFactoryClientOptions = new WebApplicationFactoryClientOptions { HandleCookies = false };
        var client = _factory.CreateClient(webApplicationFactoryClientOptions);
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var tempEmail = $"phase4_user_{suffix}@tomato.vn";

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TomatoDbContext>();

        try
        {
            // 1. Public endpoints
            foreach (var pubUrl in new[]
            {
                "/api/cms/pages",
                "/api/cms/pages/about-us",
                "/api/cms/sections",
                "/api/cms/faqs",
                "/api/settings/public",
                "/api/banners",
                "/api/campaigns/active"
            })
            {
                (await client.GetAsync(pubUrl)).StatusCode.Should().Be(HttpStatusCode.OK);
            }

            // 2. Normal user blocked from Admin & CMS admin endpoints
            var reg = await client.PostAsJsonAsync("/api/user/register", new { name = "P4 User", email = tempEmail, password = "Password@123" });
            using var regDoc = JsonDocument.Parse(await reg.Content.ReadAsStringAsync());
            var userToken = regDoc.RootElement.GetProperty("token").GetString()!;

            foreach (var protectedUrl in new[] { "/api/admin/users", "/api/admin/analytics", "/api/cms/admin/pages", "/api/settings" })
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, protectedUrl);
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", userToken);
                (await client.SendAsync(req)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            }

            // 3. Admin read endpoints
            var adminToken = await LoginAsAdminAsync(client);
            foreach (var adminUrl in new[]
            {
                "/api/admin/users",
                "/api/admin/restaurants",
                "/api/admin/orders",
                "/api/admin/payments",
                "/api/admin/reviews",
                "/api/admin/tickets",
                "/api/admin/analytics?year=2026",
                "/api/admin/media",
                "/api/admin/audit-logs",
                "/api/banners/admin",
                "/api/campaigns/admin",
                "/api/cms/admin/pages",
                "/api/cms/admin/sections",
                "/api/cms/admin/faqs",
                "/api/settings"
            })
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, adminUrl);
                req.Headers.Add("token", adminToken);
                (await client.SendAsync(req)).StatusCode.Should().Be(HttpStatusCode.OK);
            }
        }
        finally
        {
            await db.Users.Where(u => u.Email == tempEmail).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task AdminWorkflows_PartnerApprovalMediaGuardTicketsAndCampaignCrud_ShouldWorkEndToEnd()
    {
        var webApplicationFactoryClientOptions = new WebApplicationFactoryClientOptions { HandleCookies = false };
        var client = _factory.CreateClient(webApplicationFactoryClientOptions);
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var partnerEmail = $"partner_{suffix}@tomato.vn";

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TomatoDbContext>();

        int? partnerRestaurantId = null;
        int? campaignId = null;
        int? bannerId = null;
        int? ticketId = null;
        string? uploadedFilename = null;

        try
        {
            var adminToken = await LoginAsAdminAsync(client);

            // 1. User applies as Partner -> Admin approves -> promotes user role to "merchant"
            var reg = await client.PostAsJsonAsync("/api/user/register", new { name = "Partner Applicant", email = partnerEmail, password = "Password@123" });
            using var regDoc = JsonDocument.Parse(await reg.Content.ReadAsStringAsync());
            var partnerToken = regDoc.RootElement.GetProperty("token").GetString()!;

            using (var form = new MultipartFormDataContent())
            {
                var stringContent = new StringContent($"Partner Kitchen {suffix}");
                form.Add(stringContent, "name");
                var stringContent2 = new StringContent("Authentic Viet");
                form.Add(stringContent2, "description");
                var stringContent3 = new StringContent("99 Nguyen Hue");
                form.Add(stringContent3, "address");
                var stringContent4 = new StringContent("TP Ho Chi Minh");
                form.Add(stringContent4, "province");

                using var applyReq = new HttpRequestMessage(HttpMethod.Post, "/api/restaurant/apply");
                applyReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", partnerToken);
                applyReq.Content = form;
                var applyRes = await client.SendAsync(applyReq);
                applyRes.StatusCode.Should().Be(HttpStatusCode.Created);
                using var doc = JsonDocument.Parse(await applyRes.Content.ReadAsStringAsync());
                partnerRestaurantId = doc.RootElement.GetProperty("data").GetProperty("id").GetInt32();
            }

            using (var appReq = new HttpRequestMessage(HttpMethod.Patch, $"/api/admin/restaurants/{partnerRestaurantId}/approval"))
            {
                appReq.Headers.Add("token", adminToken);
                appReq.Content = JsonContent.Create(new { decision = "approved" });
                var appRes = await client.SendAsync(appReq);
                appRes.StatusCode.Should().Be(HttpStatusCode.OK);
            }

            var promotedUser = await db.Users.AsNoTracking().FirstAsync(u => u.Email == partnerEmail);
            promotedUser.Role.Should().Be("merchant");

            // 2. Media upload + Banner reference guard (409 unless deleted / forced)
            using (var mediaForm = new MultipartFormDataContent())
            {
                var img = new ByteArrayContent([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
                img.Headers.ContentType = new MediaTypeHeaderValue("image/png");
                mediaForm.Add(img, "image", $"banner-{suffix}.png");

                using var upReq = new HttpRequestMessage(HttpMethod.Post, "/api/admin/media/upload");
                upReq.Headers.Add("token", adminToken);
                upReq.Content = mediaForm;
                var upRes = await client.SendAsync(upReq);
                upRes.StatusCode.Should().Be(HttpStatusCode.Created);
                using var doc = JsonDocument.Parse(await upRes.Content.ReadAsStringAsync());
                uploadedFilename = doc.RootElement.GetProperty("data").GetProperty("filename").GetString()!;
            }

            using (var bannerForm = new MultipartFormDataContent())
            {
                var stringContent = new StringContent($"Banner {suffix}");
                bannerForm.Add(stringContent, "title");
                var stringContent2 = new StringContent(uploadedFilename!);
                bannerForm.Add(stringContent2, "image");
                using var bReq = new HttpRequestMessage(HttpMethod.Post, "/api/banners");
                bReq.Headers.Add("token", adminToken);
                bReq.Content = bannerForm;
                var bRes = await client.SendAsync(bReq);
                bRes.StatusCode.Should().Be(HttpStatusCode.Created);
                using var doc = JsonDocument.Parse(await bRes.Content.ReadAsStringAsync());
                bannerId = doc.RootElement.GetProperty("data").GetProperty("id").GetInt32();
            }

            // Referenced media returns 409 Conflict
            using (var delReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/admin/media/{uploadedFilename}"))
            {
                delReq.Headers.Add("token", adminToken);
                (await client.SendAsync(delReq)).StatusCode.Should().Be(HttpStatusCode.Conflict);
            }

            // Delete banner removes disk file too (so bannerId = null)
            using (var delBanner = new HttpRequestMessage(HttpMethod.Delete, $"/api/banners/{bannerId}"))
            {
                delBanner.Headers.Add("token", adminToken);
                (await client.SendAsync(delBanner)).StatusCode.Should().Be(HttpStatusCode.OK);
                bannerId = null;
                uploadedFilename = null;
            }

            // 3. Campaign CRUD
            using (var cReq = new HttpRequestMessage(HttpMethod.Post, "/api/campaigns/admin"))
            {
                cReq.Headers.Add("token", adminToken);
                cReq.Content = JsonContent.Create(new { name = $"Campaign {suffix}", status = "active" });
                var cRes = await client.SendAsync(cReq);
                cRes.StatusCode.Should().Be(HttpStatusCode.Created);
                using var doc = JsonDocument.Parse(await cRes.Content.ReadAsStringAsync());
                campaignId = doc.RootElement.GetProperty("data").GetProperty("id").GetInt32();
            }

            using (var delCReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/campaigns/admin/{campaignId}"))
            {
                delCReq.Headers.Add("token", adminToken);
                (await client.SendAsync(delCReq)).StatusCode.Should().Be(HttpStatusCode.OK);
                campaignId = null;
            }

            // 4. Support Ticket Contact + Admin Resolve
            var contactRes = await client.PostAsJsonAsync("/api/tickets/contact", new
            {
                name = "Contact User",
                email = "contact@test.vn",
                subject = $"Question {suffix}",
                description = "Need help with delivery"
            });
            contactRes.StatusCode.Should().Be(HttpStatusCode.Created);
            using (var doc = JsonDocument.Parse(await contactRes.Content.ReadAsStringAsync()))
            {
                ticketId = doc.RootElement.GetProperty("data").GetProperty("id").GetInt32();
            }

            using (var resReq = new HttpRequestMessage(HttpMethod.Patch, $"/api/admin/tickets/{ticketId}"))
            {
                resReq.Headers.Add("token", adminToken);
                resReq.Content = JsonContent.Create(new { status = "resolved", resolutionNote = "Handled" });
                (await client.SendAsync(resReq)).StatusCode.Should().Be(HttpStatusCode.OK);
            }
        }
        finally
        {
            if (ticketId.HasValue)
            {
                await db.SupportTickets.Where(t => t.Id == ticketId.Value).ExecuteDeleteAsync();
            }
            if (campaignId.HasValue)
            {
                await db.Campaigns.Where(c => c.Id == campaignId.Value).ExecuteDeleteAsync();
            }
            if (bannerId.HasValue)
            {
                await db.Banners.Where(b => b.Id == bannerId.Value).ExecuteDeleteAsync();
            }
            if (partnerRestaurantId.HasValue)
            {
                await db.Restaurants.Where(r => r.Id == partnerRestaurantId.Value).ExecuteDeleteAsync();
            }

            var partnerUser = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == partnerEmail);
            if (partnerUser is not null)
            {
                await db.AuditLogs.Where(a => a.ActorId == partnerUser.Id).ExecuteDeleteAsync();
                await db.Users.Where(u => u.Id == partnerUser.Id).ExecuteDeleteAsync();
            }

            await db.AuditLogs
                .Where(a => a.EntityId == uploadedFilename || a.Action == "PARTNER_APPROVE" || a.Action == "MEDIA_UPLOAD" || a.Action == "MEDIA_DELETE" || a.Action == "BANNER_CREATE" || a.Action == "BANNER_DELETE" || a.Action == "CAMPAIGN_CREATE" || a.Action == "CAMPAIGN_DELETE" || a.Action == "TICKET_RESOLVE")
                .ExecuteDeleteAsync();
        }
    }
}
