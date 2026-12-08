using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface IFoodService
{
    Task<FoodDto> CreateFoodAsync(AddFoodRequest request, UploadedFilePayload? imageFile, ActorContext actor, CancellationToken ct = default);
    Task<FoodListResult> GetFoodsAsync(FoodQueryRequest query, CancellationToken ct = default);
    Task<SearchSuggestionsDto> GetSearchSuggestionsAsync(string? query, int limit = 8, CancellationToken ct = default);
    Task<FoodDto> GetFoodByIdAsync(int foodId, CancellationToken ct = default);
    Task<FoodDto> UpdateFoodAsync(UpdateFoodRequest request, UploadedFilePayload? imageFile, ActorContext actor, CancellationToken ct = default);
    Task<FoodDto> DeleteFoodAsync(int foodId, ActorContext actor, CancellationToken ct = default);
}
