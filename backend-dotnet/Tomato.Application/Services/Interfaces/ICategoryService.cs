using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> ListCategoriesAsync(bool activeOnly = false, CancellationToken ct = default);
    Task<IReadOnlyList<CategoryDto>> SeedDefaultsAsync(ActorContext actor, CancellationToken ct = default);
    Task<CategoryDto> CreateCategoryAsync(CreateCategoryRequest request, ActorContext actor, CancellationToken ct = default);
    Task<CategoryDto> UpdateCategoryAsync(int id, UpdateCategoryRequest request, ActorContext actor, CancellationToken ct = default);
    Task DeleteCategoryAsync(int id, ActorContext actor, CancellationToken ct = default);
}
