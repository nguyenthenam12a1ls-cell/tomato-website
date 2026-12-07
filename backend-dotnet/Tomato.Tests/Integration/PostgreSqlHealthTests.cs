using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Tomato.Application.Interfaces.ExternalServices;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Tests.Integration;

[Collection("LivePostgresIntegration")]
public sealed class PostgreSqlHealthTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public PostgreSqlHealthTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            IntegrationTestDefaults.Configure(builder);
        });
    }

    [Fact]
    public async Task GetHealthDb_AgainstPostgreSqlTestDb_ShouldConnectAndReturnAll22TableCounts()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/health/db");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        root.GetProperty("success").GetBoolean().Should().BeTrue();

        var data = root.GetProperty("data");
        data.GetProperty("connected").GetBoolean().Should().BeTrue();

        var counts = data.GetProperty("tableCounts");
        counts.EnumerateObject().Should().HaveCount(22);
        counts.GetProperty("Food").GetInt32().Should().Be(63);
        counts.GetProperty("Category").GetInt32().Should().Be(8);
        counts.GetProperty("Restaurant").GetInt32().Should().Be(8);
        counts.GetProperty("FlashSale").GetInt32().Should().Be(8);
        counts.GetProperty("Voucher").GetInt32().Should().Be(3);
        counts.GetProperty("User").GetInt32().Should().BeGreaterThanOrEqualTo(2);
    }

    [Fact]
    public async Task EfCoreMappings_ShouldMaterializeAll22TablesAndVerifyLiveAdminBcryptHash()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TomatoDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        db.Database.GetDbConnection().Database.Should().Be("tomato_website_test");

        // Materialize at least one row (or execute full column projection) for every single one of the 22 DbSets
        _ = await db.Users.AsNoTracking().FirstOrDefaultAsync();
        var firstFood = await db.Foods.AsNoTracking().OrderBy(f => f.Id).FirstOrDefaultAsync();
        firstFood.Should().NotBeNull();
        firstFood!.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);

        var firstRestaurant = await db.Restaurants.AsNoTracking().OrderBy(r => r.Id).FirstOrDefaultAsync();
        firstRestaurant.Should().NotBeNull();

        _ = await db.UserTastePreferences.AsNoTracking().FirstOrDefaultAsync();
        _ = await db.Banners.AsNoTracking().FirstOrDefaultAsync();
        _ = await db.SystemSettings.AsNoTracking().FirstOrDefaultAsync();
        _ = await db.Carts.AsNoTracking().FirstOrDefaultAsync();
        _ = await db.CartItems.AsNoTracking().FirstOrDefaultAsync();
        _ = await db.Orders.AsNoTracking().FirstOrDefaultAsync();
        _ = await db.OrderItems.AsNoTracking().FirstOrDefaultAsync();
        _ = await db.Vouchers.AsNoTracking().FirstOrDefaultAsync();
        _ = await db.VoucherUsages.AsNoTracking().FirstOrDefaultAsync();
        _ = await db.Categories.AsNoTracking().FirstOrDefaultAsync();
        _ = await db.AuditLogs.AsNoTracking().FirstOrDefaultAsync();
        _ = await db.Reviews.AsNoTracking().FirstOrDefaultAsync();
        _ = await db.Wishlists.AsNoTracking().FirstOrDefaultAsync();
        _ = await db.FlashSales.AsNoTracking().FirstOrDefaultAsync();
        _ = await db.CmsPages.AsNoTracking().FirstOrDefaultAsync();
        _ = await db.HomeSections.AsNoTracking().FirstOrDefaultAsync();
        _ = await db.FaqItems.AsNoTracking().FirstOrDefaultAsync();
        _ = await db.SupportTickets.AsNoTracking().FirstOrDefaultAsync();
        _ = await db.Campaigns.AsNoTracking().FirstOrDefaultAsync();

        var admin = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == "admin@tomato.vn");
        admin.Should().NotBeNull();
        admin!.Role.Should().Be("admin");
        admin.Password.Should().NotBeNullOrWhiteSpace();
        passwordHasher.Verify("Admin@12345", admin.Password!).Should().BeTrue();
    }
}
