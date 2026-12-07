using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public interface ICartRepository
{
    Task<bool> UserExistsAsync(int userId, CancellationToken ct = default);
    Task<Cart> GetOrCreateCartWithItemsAsync(int userId, CancellationToken ct = default);
    Task IncrementItemAsync(int cartId, int foodId, CancellationToken ct = default);
    Task DecrementItemAsync(int cartId, int foodId, CancellationToken ct = default);
}
