using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public interface IReviewRepository
{
    Task<bool> HasUserPurchasedFoodAsync(int userId, int foodId, CancellationToken ct = default);
    Task<Review> CreateAsync(Review review, CancellationToken ct = default);
    Task<IReadOnlyList<Review>> FindByFoodIdWithUserAsync(int foodId, CancellationToken ct = default);
}
