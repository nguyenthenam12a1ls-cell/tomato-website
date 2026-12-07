using Tomato.Application.DTOs.Responses;
using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public interface ICampaignRepository
{
    Task<IReadOnlyList<Campaign>> FindAllOrderedAsync(CancellationToken ct = default);
    Task<Campaign?> FindBySlugAsync(string slug, CancellationToken ct = default);
    Task<Campaign?> FindByIdAsync(int id, CancellationToken ct = default);
    Task<Campaign> CreateAsync(Campaign campaign, CancellationToken ct = default);
    Task<Campaign> UpdateAsync(Campaign campaign, CancellationToken ct = default);
    Task DeleteAsync(Campaign campaign, CancellationToken ct = default);
}
