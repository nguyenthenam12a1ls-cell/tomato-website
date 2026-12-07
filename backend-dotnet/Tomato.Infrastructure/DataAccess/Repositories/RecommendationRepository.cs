using Microsoft.EntityFrameworkCore;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Entities;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed class RecommendationRepository : IRecommendationRepository
{
    private readonly TomatoDbContext _db;

    public RecommendationRepository(TomatoDbContext db) => _db = db;

    public async Task<IReadOnlyList<OrderItem>> FindUserOrderHistoryWithFoodAsync(int userId, CancellationToken ct = default) =>
        await _db.OrderItems
            .AsNoTracking()
            .Where(oi => oi.Order.UserId == userId)
            .Include(oi => oi.Food)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Food>> FindFoodsByTopCategoryAsync(string? category, int limit = 4, CancellationToken ct = default)
    {
        var query = _db.Foods.AsNoTracking().Where(f => f.IsAvailable);
        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(f => f.Category == category);
        }

        return await query
            .Include(f => f.Restaurant)
            .OrderByDescending(f => f.CreatedAt)
            .Take(limit)
            .ToListAsync(ct);
    }

    public async Task<UserTastePreference?> FindUserTastePreferenceAsync(int userId, CancellationToken ct = default) =>
        await _db.UserTastePreferences.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId, ct);

    public async Task<UserTastePreference> UpsertUserTastePreferenceAsync(
        int userId,
        int spicyTolerance,
        bool isVegetarian,
        string dislikedIngredientsJson,
        string allergensJson,
        string preferredDietsJson,
        CancellationToken ct = default)
    {
        var existing = await _db.UserTastePreferences.FirstOrDefaultAsync(p => p.UserId == userId, ct);
        var now = DateTime.UtcNow;

        if (existing is null)
        {
            existing = new UserTastePreference
            {
                UserId = userId,
                SpicyTolerance = spicyTolerance,
                IsVegetarian = isVegetarian,
                DislikedIngredients = dislikedIngredientsJson,
                Allergens = allergensJson,
                PreferredDiets = preferredDietsJson,
                CreatedAt = now,
                UpdatedAt = now
            };
            await _db.UserTastePreferences.AddAsync(existing, ct);
        }
        else
        {
            existing.SpicyTolerance = spicyTolerance;
            existing.IsVegetarian = isVegetarian;
            existing.DislikedIngredients = dislikedIngredientsJson;
            existing.Allergens = allergensJson;
            existing.PreferredDiets = preferredDietsJson;
            existing.UpdatedAt = now;
        }

        await _db.SaveChangesAsync(ct);
        return existing;
    }

    public async Task<IReadOnlyList<Food>> FindAvailableFoodsPoolAsync(int limit = 40, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        return await _db.Foods
            .AsNoTracking()
            .Where(f => f.IsAvailable)
            .Include(f => f.Restaurant)
            .Include(f => f.FlashSales.Where(fs => fs.IsActive && fs.EndsAt > now))
            .OrderByDescending(f => f.CreatedAt)
            .Take(limit)
            .ToListAsync(ct);
    }
}
