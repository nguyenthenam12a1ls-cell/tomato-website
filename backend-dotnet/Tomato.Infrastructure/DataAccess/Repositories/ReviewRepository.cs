using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed class ReviewRepository : IReviewRepository
{
    private readonly TomatoDbContext _db;

    public ReviewRepository(TomatoDbContext db)
    {
        _db = db;
    }

    public async Task<bool> HasUserPurchasedFoodAsync(int userId, int foodId, CancellationToken ct = default)
    {
        return await _db.OrderItems
            .AsNoTracking()
            .AnyAsync(oi => oi.FoodId == foodId && oi.Order.UserId == userId, ct);
    }

    public async Task<Review> CreateAsync(Review review, CancellationToken ct = default)
    {
        await _db.Reviews.AddAsync(review, ct);
        await _db.SaveChangesAsync(ct);
        return review;
    }

    public async Task<IReadOnlyList<Review>> FindByFoodIdWithUserAsync(int foodId, CancellationToken ct = default)
    {
        return await _db.Reviews
            .AsNoTracking()
            .Where(r => r.FoodId == foodId)
            .Include(r => r.User)
            .ToListAsync(ct);
    }
}
