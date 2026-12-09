using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed class FoodRepository : IFoodRepository
{
    private readonly TomatoDbContext _db;

    public FoodRepository(TomatoDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Food>> FindAllWithDetailsAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        return await _db.Foods
            .AsNoTracking()
            .Include(f => f.Restaurant)
            .Include(f => f.FlashSales.Where(fs => fs.IsActive && fs.EndsAt > now))
            .OrderByDescending(f => f.Id)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyDictionary<int, (double AverageRating, int ReviewCount)>> FindFoodRatingSummariesAsync(CancellationToken ct = default)
    {
        var rows = await _db.Reviews
            .AsNoTracking()
            .GroupBy(r => r.FoodId)
            .Select(g => new
            {
                FoodId = g.Key,
                Avg = g.Average(r => (double)r.Rating),
                Count = g.Count()
            })
            .ToListAsync(ct);

        return rows.ToDictionary(r => r.FoodId, r => (r.Avg, r.Count));
    }

    public async Task<Food?> FindByIdWithDetailsAsync(int id, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        return await _db.Foods
            .AsNoTracking()
            .Include(f => f.Restaurant)
            .Include(f => f.FlashSales.Where(fs => fs.IsActive && fs.EndsAt > now))
            .FirstOrDefaultAsync(f => f.Id == id, ct);
    }

    public async Task<Food?> FindByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.Foods.FirstOrDefaultAsync(f => f.Id == id, ct);
    }

    public async Task<Food> CreateAsync(Food food, CancellationToken ct = default)
    {
        await _db.Foods.AddAsync(food, ct);
        await _db.SaveChangesAsync(ct);
        return food;
    }

    public async Task<Food> UpdateAsync(Food food, CancellationToken ct = default)
    {
        _db.Foods.Update(food);
        await _db.SaveChangesAsync(ct);
        return food;
    }

    public async Task DeleteAsync(Food food, CancellationToken ct = default)
    {
        _db.Foods.Remove(food);
        await _db.SaveChangesAsync(ct);
    }
}
