using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface IMerchantService
{
    Task<MerchantProfileResponseDto> GetProfileAsync(int userId, int restaurantId, CancellationToken ct = default);
    Task<RestaurantDto> UpdateRestaurantAsync(
        int actorUserId,
        int restaurantId,
        UpdateMerchantRestaurantRequest request,
        UploadedFilePayload? imageFile,
        UploadedFilePayload? logoFile,
        CancellationToken ct = default);
    Task<IReadOnlyList<MerchantFoodDto>> ListFoodsAsync(int restaurantId, CancellationToken ct = default);
    Task<FoodDto> CreateFoodAsync(
        int actorUserId,
        int restaurantId,
        AddFoodRequest request,
        UploadedFilePayload? imageFile,
        CancellationToken ct = default);
    Task<FoodDto> UpdateFoodAsync(
        int actorUserId,
        int restaurantId,
        int foodId,
        UpdateFoodRequest request,
        UploadedFilePayload? imageFile,
        CancellationToken ct = default);
    Task<MerchantInventoryFoodDto> UpdateFoodInventoryAsync(
        int actorUserId,
        int restaurantId,
        int foodId,
        UpdateMerchantInventoryRequest request,
        CancellationToken ct = default);
    Task DeleteFoodAsync(int actorUserId, int restaurantId, int foodId, CancellationToken ct = default);
    Task<PagedItemsResult<OrderDto>> ListOrdersAsync(int restaurantId, MerchantOrdersQueryRequest query, CancellationToken ct = default);
    Task<OrderDto> UpdateOrderStatusAsync(int actorUserId, int restaurantId, int orderId, string newStatus, CancellationToken ct = default);
    Task<MerchantAnalyticsDto> GetAnalyticsAsync(int restaurantId, int? year, CancellationToken ct = default);
    Task<PagedItemsResult<MerchantReviewItemDto>> ListReviewsAsync(int restaurantId, MerchantReviewsQueryRequest query, CancellationToken ct = default);
}
