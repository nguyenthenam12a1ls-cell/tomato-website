using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface IReviewService
{
    Task<ReviewDto> AddReviewAsync(int userId, AddReviewRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<ReviewDto>> GetReviewsByFoodAsync(int foodId, CancellationToken ct = default);
}
