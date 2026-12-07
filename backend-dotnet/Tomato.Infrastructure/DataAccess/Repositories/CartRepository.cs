using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed class CartRepository : ICartRepository
{
    private readonly TomatoDbContext _db;

    public CartRepository(TomatoDbContext db) => _db = db;

    public async Task<bool> UserExistsAsync(int userId, CancellationToken ct = default) =>
        await _db.Users.AsNoTracking().AnyAsync(u => u.Id == userId, ct);

    public async Task<Cart> GetOrCreateCartWithItemsAsync(int userId, CancellationToken ct = default)
    {
        var cart = await _db.Carts
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.UserId == userId, ct);

        if (cart is not null)
        {
            return cart;
        }

        var now = DateTime.UtcNow;
        cart = new Cart
        {
            UserId = userId,
            CreatedAt = now,
            UpdatedAt = now
        };
        await _db.Carts.AddAsync(cart, ct);
        await _db.SaveChangesAsync(ct);
        return cart;
    }

    public async Task IncrementItemAsync(int cartId, int foodId, CancellationToken ct = default)
    {
        var existing = await _db.CartItems
            .FirstOrDefaultAsync(ci => ci.CartId == cartId && ci.FoodId == foodId, ct);

        var now = DateTime.UtcNow;
        if (existing is not null)
        {
            existing.Quantity += 1;
            existing.UpdatedAt = now;
        }
        else
        {
            await _db.CartItems.AddAsync(new CartItem
            {
                CartId = cartId,
                FoodId = foodId,
                Quantity = 1,
                CreatedAt = now,
                UpdatedAt = now
            }, ct);
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task DecrementItemAsync(int cartId, int foodId, CancellationToken ct = default)
    {
        var existing = await _db.CartItems
            .FirstOrDefaultAsync(ci => ci.CartId == cartId && ci.FoodId == foodId, ct);

        if (existing is null) return;

        if (existing.Quantity > 1)
        {
            existing.Quantity -= 1;
            existing.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            _db.CartItems.Remove(existing);
        }

        await _db.SaveChangesAsync(ct);
    }
}
