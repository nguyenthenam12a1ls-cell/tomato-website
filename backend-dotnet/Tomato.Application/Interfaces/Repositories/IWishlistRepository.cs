using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public interface IWishlistRepository
{
    Task<Wishlist?> FindByUserAndFoodAsync(int userId, int foodId, CancellationToken ct = default);
    Task AddAsync(int userId, int foodId, CancellationToken ct = default);
    Task DeleteAsync(Wishlist wishlist, CancellationToken ct = default);
    Task<IReadOnlyList<Wishlist>> FindByUserIdWithFoodAsync(int userId, CancellationToken ct = default);
}
