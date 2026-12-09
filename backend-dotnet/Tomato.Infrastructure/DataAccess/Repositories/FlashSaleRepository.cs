using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed class FlashSaleRepository : IFlashSaleRepository
{
    private readonly TomatoDbContext _db;

    public FlashSaleRepository(TomatoDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<FlashSale>> FindActiveWithFoodAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        return await _db.FlashSales
            .AsNoTracking()
            .Where(fs => fs.IsActive && fs.EndsAt > now)
            .Include(fs => fs.Food)
            .OrderByDescending(fs => fs.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<Food?> FindFoodByIdAsync(int foodId, CancellationToken ct = default)
    {
        return await _db.Foods.AsNoTracking().FirstOrDefaultAsync(f => f.Id == foodId, ct);
    }

    public async Task<IReadOnlyList<Food>> FindAvailableFoodsAsync(CancellationToken ct = default)
    {
        return await _db.Foods
            .AsNoTracking()
            .Where(f => f.IsAvailable && f.StockQuantity > 0)
            .ToListAsync(ct);
    }

    public async Task<FlashSale> CreateWithFoodAsync(FlashSale flashSale, CancellationToken ct = default)
    {
        await _db.FlashSales.AddAsync(flashSale, ct);
        await _db.SaveChangesAsync(ct);
        await _db.Entry(flashSale).Reference(fs => fs.Food).LoadAsync(ct);
        return flashSale;
    }

    public async Task<IReadOnlyList<FlashSale>> ReplaceActiveBatchAsync(IReadOnlyList<FlashSale> entries, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        await _db.FlashSales.ExecuteDeleteAsync(ct);
        if (entries.Count > 0)
        {
            await _db.FlashSales.AddRangeAsync(entries, ct);
            await _db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
        return await FindActiveWithFoodAsync(ct);
    }

    public async Task<FlashSale?> FindByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.FlashSales.FirstOrDefaultAsync(fs => fs.Id == id, ct);
    }

    public async Task DeleteAsync(FlashSale flashSale, CancellationToken ct = default)
    {
        _db.FlashSales.Remove(flashSale);
        await _db.SaveChangesAsync(ct);
    }
}
