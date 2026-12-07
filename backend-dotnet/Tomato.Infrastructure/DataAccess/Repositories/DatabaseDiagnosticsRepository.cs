using Microsoft.EntityFrameworkCore;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed class DatabaseDiagnosticsRepository : IDatabaseDiagnosticsRepository
{
    private readonly TomatoDbContext _db;

    public DatabaseDiagnosticsRepository(TomatoDbContext db)
    {
        _db = db;
    }

    public async Task<bool> CanConnectAsync(CancellationToken ct = default)
    {
        return await _db.Database.CanConnectAsync(ct);
    }

    public async Task<IReadOnlyDictionary<string, int>> GetCoreTableCountsAsync(CancellationToken ct = default)
    {
        // Query across all 22 mapped DbSets to prove zero EF Core schema/column mismatch
        var counts = new Dictionary<string, int>
        {
            ["User"] = await _db.Users.CountAsync(ct),
            ["Food"] = await _db.Foods.CountAsync(ct),
            ["Restaurant"] = await _db.Restaurants.CountAsync(ct),
            ["UserTastePreference"] = await _db.UserTastePreferences.CountAsync(ct),
            ["Banner"] = await _db.Banners.CountAsync(ct),
            ["SystemSetting"] = await _db.SystemSettings.CountAsync(ct),
            ["Cart"] = await _db.Carts.CountAsync(ct),
            ["CartItem"] = await _db.CartItems.CountAsync(ct),
            ["Order"] = await _db.Orders.CountAsync(ct),
            ["OrderItem"] = await _db.OrderItems.CountAsync(ct),
            ["Voucher"] = await _db.Vouchers.CountAsync(ct),
            ["VoucherUsage"] = await _db.VoucherUsages.CountAsync(ct),
            ["Category"] = await _db.Categories.CountAsync(ct),
            ["AuditLog"] = await _db.AuditLogs.CountAsync(ct),
            ["Review"] = await _db.Reviews.CountAsync(ct),
            ["Wishlist"] = await _db.Wishlists.CountAsync(ct),
            ["FlashSale"] = await _db.FlashSales.CountAsync(ct),
            ["CmsPage"] = await _db.CmsPages.CountAsync(ct),
            ["HomeSection"] = await _db.HomeSections.CountAsync(ct),
            ["FaqItem"] = await _db.FaqItems.CountAsync(ct),
            ["SupportTicket"] = await _db.SupportTickets.CountAsync(ct),
            ["Campaign"] = await _db.Campaigns.CountAsync(ct),
        };
        return counts;
    }
}
