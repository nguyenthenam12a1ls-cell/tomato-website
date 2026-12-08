using Tomato.Application.DTOs.Responses;
using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public interface IFoodRepository
{
    Task<IReadOnlyList<Food>> FindAllWithDetailsAsync(CancellationToken ct = default);
    Task<IReadOnlyDictionary<int, (double AverageRating, int ReviewCount)>> FindFoodRatingSummariesAsync(CancellationToken ct = default);
    Task<Food?> FindByIdWithDetailsAsync(int id, CancellationToken ct = default);
    Task<Food?> FindByIdAsync(int id, CancellationToken ct = default);
    Task<Food> CreateAsync(Food food, CancellationToken ct = default);
    Task<Food> UpdateAsync(Food food, CancellationToken ct = default);
    Task DeleteAsync(Food food, CancellationToken ct = default);
}
