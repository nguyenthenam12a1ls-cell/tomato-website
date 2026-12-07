using Tomato.Application.DTOs.Responses;
using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public interface IBannerRepository
{
    Task<IReadOnlyList<Banner>> FindActiveOrderedAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Banner>> FindAllOrderedAsync(CancellationToken ct = default);
    Task<Banner?> FindByIdAsync(int id, CancellationToken ct = default);
    Task<Banner> CreateAsync(Banner banner, CancellationToken ct = default);
    Task<Banner> UpdateAsync(Banner banner, CancellationToken ct = default);
    Task DeleteAsync(Banner banner, CancellationToken ct = default);
}
