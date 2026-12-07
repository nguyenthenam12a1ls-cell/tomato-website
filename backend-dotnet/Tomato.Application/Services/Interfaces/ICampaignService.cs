using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface ICampaignService
{
    Task<IReadOnlyList<CampaignDto>> ListActiveCampaignsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CampaignDto>> ListAllCampaignsAsync(CancellationToken ct = default);
    Task<CampaignDto> CreateCampaignAsync(UpsertCampaignRequest request, ActorContext actor, CancellationToken ct = default);
    Task<CampaignDto> UpdateCampaignAsync(int id, UpsertCampaignRequest request, ActorContext actor, CancellationToken ct = default);
    Task DeleteCampaignAsync(int id, ActorContext actor, CancellationToken ct = default);
}
