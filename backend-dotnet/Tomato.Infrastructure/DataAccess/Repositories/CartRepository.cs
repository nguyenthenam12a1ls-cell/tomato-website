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

    public CartRepository(TomatoDbContext db)
    {
        _db = db;
    }

    public async Task<bool> UserExistsAsync(int userId, CancellationToken ct = default)
    {
        return await _db.Users.AsNoTracking().AnyAsync(u => u.Id == userId, ct);
    }

    public async Task<Cart> GetOrCreateCartWithItemsAsync(int userId, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var cart = await _db.Carts
            .Include(c => c.Items)
            .ThenInclude(ci => ci.Food)
            .ThenInclude(f => f.FlashSales.Where(fs => fs.IsActive && fs.EndsAt > now))
            .FirstOrDefaultAsync(c => c.UserId == userId, ct);

        if (cart is not null)
        {
            return cart;
        }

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

    public async Task IncrementItemAsync(int cartId, int foodId, string optionHash = "default", string optionsJson = "{}", int quantity = 1, CancellationToken ct = default)
    {
        var normalizedHash = string.IsNullOrWhiteSpace(optionHash) ? "default" : optionHash.Trim();
        var addQty = Math.Max(1, quantity);
        var existing = await _db.CartItems
            .FirstOrDefaultAsync(ci => ci.CartId == cartId && ci.FoodId == foodId && ci.OptionHash == normalizedHash, ct);

        var now = DateTime.UtcNow;
        if (existing is not null)
        {
            existing.Quantity += addQty;
            if (!string.IsNullOrWhiteSpace(optionsJson))
            {
                existing.OptionsJson = optionsJson;
            }
            existing.UpdatedAt = now;
        }
        else
        {
            var cartItem = new CartItem
            {
                CartId = cartId,
                FoodId = foodId,
                OptionHash = normalizedHash,
                OptionsJson = string.IsNullOrWhiteSpace(optionsJson) ? "{}" : optionsJson,
                Quantity = addQty,
                CreatedAt = now,
                UpdatedAt = now
            };
            await _db.CartItems.AddAsync(cartItem, ct);
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task DecrementItemAsync(int cartId, int foodId, string? optionHash = null, CancellationToken ct = default)
    {
        CartItem? existing = null;
        if (!string.IsNullOrWhiteSpace(optionHash))
        {
            var normalizedHash = optionHash.Trim();
            existing = await _db.CartItems
                .FirstOrDefaultAsync(ci => ci.CartId == cartId && ci.FoodId == foodId && ci.OptionHash == normalizedHash, ct);
        }
        else
        {
            existing = await _db.CartItems
                .Where(ci => ci.CartId == cartId && ci.FoodId == foodId)
                .OrderByDescending(ci => ci.UpdatedAt)
                .FirstOrDefaultAsync(ct);
        }

        if (existing is null)
        {
            return;
        }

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
