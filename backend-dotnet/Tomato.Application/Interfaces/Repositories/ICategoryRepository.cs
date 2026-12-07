using Tomato.Application.DTOs.Responses;
using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> FindAllOrderedAsync(bool onlyActive = false, CancellationToken ct = default);
    Task<Category?> FindByIdAsync(int id, CancellationToken ct = default);
    Task<Category?> FindByNameOrSlugAsync(string name, string slug, CancellationToken ct = default);
    Task<Category> CreateAsync(Category category, CancellationToken ct = default);
    Task<Category> UpdateAsync(Category category, CancellationToken ct = default);
    Task DeleteAsync(Category category, CancellationToken ct = default);
}
