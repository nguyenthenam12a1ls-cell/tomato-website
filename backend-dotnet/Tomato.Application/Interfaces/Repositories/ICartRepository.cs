using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public interface ICartRepository
{
    Task<bool> UserExistsAsync(int userId, CancellationToken ct = default);
    Task<Cart> GetOrCreateCartWithItemsAsync(int userId, CancellationToken ct = default);
    Task IncrementItemAsync(int cartId, int foodId, string optionHash = "default", string optionsJson = "{}", int quantity = 1, CancellationToken ct = default);
    Task DecrementItemAsync(int cartId, int foodId, string? optionHash = null, CancellationToken ct = default);
}
