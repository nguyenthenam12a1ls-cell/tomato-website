using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface IRecommendationService
{
    Task<TastePreferenceDto> GetTastePreferenceAsync(int userId, CancellationToken ct = default);
    Task<TastePreferenceDto> UpdateTastePreferenceAsync(int userId, UpdateTastePreferenceRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<FoodDto>> GetRecommendationsForUserAsync(int userId, CancellationToken ct = default);
}
