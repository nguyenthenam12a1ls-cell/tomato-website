using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface IBannerService
{
    Task<IReadOnlyList<BannerDto>> ListPublicBannersAsync(string? position, CancellationToken ct = default);
    Task<IReadOnlyList<BannerDto>> ListAllBannersAsync(CancellationToken ct = default);
    Task<BannerDto> CreateBannerAsync(CreateBannerRequest request, UploadedFilePayload? imageFile, ActorContext actor, CancellationToken ct = default);
    Task<BannerDto> UpdateBannerAsync(int id, UpdateBannerRequest request, UploadedFilePayload? imageFile, ActorContext actor, CancellationToken ct = default);
    Task DeleteBannerAsync(int id, ActorContext actor, CancellationToken ct = default);
}
