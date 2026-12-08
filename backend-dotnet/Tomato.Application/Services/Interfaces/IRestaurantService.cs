using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface IRestaurantService
{
    Task<IReadOnlyList<RestaurantDto>> GetPublicApprovedAsync(CancellationToken ct = default);
    Task<IReadOnlyList<RestaurantDto>> GetAllForAdminAsync(string? approvalStatus = null, CancellationToken ct = default);
    Task<IReadOnlyList<RestaurantCollectionDto>> GetCollectionsAsync(CancellationToken ct = default);
    Task<NearbyRestaurantsResponseDto> GetNearbyRestaurantsAsync(NearbyRestaurantsQuery query, CancellationToken ct = default);
    Task<RestaurantHighlightsDto> GetRestaurantHighlightsAsync(int restaurantId, CancellationToken ct = default);
    Task<RestaurantDto> GetRestaurantByIdAsync(int id, CancellationToken ct = default);
    Task<RestaurantDto> ApplyPartnerAsync(int userId, ApplyPartnerRequest request, UploadedFilePayload? imageFile, UploadedFilePayload? logoFile, CancellationToken ct = default);
    Task<RestaurantDto?> GetMyPartnerApplicationAsync(int userId, CancellationToken ct = default);
    Task<RestaurantDto> CreateRestaurantAsync(CreateRestaurantRequest request, UploadedFilePayload? imageFile, UploadedFilePayload? logoFile, ActorContext actor, CancellationToken ct = default);
    Task<RestaurantDto> UpdateRestaurantAsync(UpdateRestaurantRequest request, UploadedFilePayload? imageFile, UploadedFilePayload? logoFile, ActorContext actor, CancellationToken ct = default);
    Task DeleteRestaurantAsync(int id, ActorContext actor, CancellationToken ct = default);
}
