using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed class WishlistRepository : IWishlistRepository
{
    private readonly TomatoDbContext _db;

    public WishlistRepository(TomatoDbContext db)
    {
        _db = db;
    }

    public async Task<Wishlist?> FindByUserAndFoodAsync(int userId, int foodId, CancellationToken ct = default)
    {
        return await _db.Wishlists.FirstOrDefaultAsync(w => w.UserId == userId && w.FoodId == foodId, ct);
    }

    public async Task AddAsync(int userId, int foodId, CancellationToken ct = default)
    {
        var wishlist = new Wishlist
        {
            UserId = userId,
            FoodId = foodId,
            CreatedAt = DateTime.UtcNow
        };
        await _db.Wishlists.AddAsync(wishlist, ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Wishlist wishlist, CancellationToken ct = default)
    {
        _db.Wishlists.Remove(wishlist);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<Wishlist>> FindByUserIdWithFoodAsync(int userId, CancellationToken ct = default)
    {
        return await _db.Wishlists
            .AsNoTracking()
            .Where(w => w.UserId == userId)
            .Include(w => w.Food)
            .ToListAsync(ct);
    }
}
