using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public interface IRecommendationRepository
{
    Task<IReadOnlyList<OrderItem>> FindUserOrderHistoryWithFoodAsync(int userId, CancellationToken ct = default);
    Task<IReadOnlyList<Food>> FindFoodsByTopCategoryAsync(string? category, int limit = 4, CancellationToken ct = default);
    Task<UserTastePreference?> FindUserTastePreferenceAsync(int userId, CancellationToken ct = default);
    Task<UserTastePreference> UpsertUserTastePreferenceAsync(
        int userId,
        int spicyTolerance,
        bool isVegetarian,
        string dislikedIngredientsJson,
        string allergensJson,
        string preferredDietsJson,
        CancellationToken ct = default);
    Task<IReadOnlyList<Food>> FindAvailableFoodsPoolAsync(int limit = 40, CancellationToken ct = default);
}
