using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Mappings;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;

namespace Tomato.Application.Services.Implementations;

public sealed class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviewRepository;

    public ReviewService(IReviewRepository reviewRepository)
    {
        _reviewRepository = reviewRepository;
    }

    public async Task<ReviewDto> AddReviewAsync(int userId, AddReviewRequest request, CancellationToken ct = default)
    {
        if (request.Rating is < 1 or > 5)
        {
            throw new BusinessRuleException("Rating phải nằm giữa 1 đến 5 sao");
        }

        if (string.IsNullOrWhiteSpace(request.Comment))
        {
            throw new BusinessRuleException("Vui lòng nhập nội dung đánh giá");
        }

        var purchased = await _reviewRepository.HasUserPurchasedFoodAsync(userId, request.FoodId, ct);
        if (!purchased)
        {
            throw new BusinessRuleException("Bạn chưa mua món này");
        }
        var review = new Review
        {
            UserId = userId,
            FoodId = request.FoodId,
            Rating = request.Rating,
            Comment = request.Comment.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        var created = await _reviewRepository.CreateAsync(review, ct);

        return created.ToDto();
    }

    public async Task<IReadOnlyList<ReviewDto>> GetReviewsByFoodAsync(int foodId, CancellationToken ct = default)
    {
        if (foodId <= 0)
        {
            throw new BusinessRuleException("ID món ăn không hợp lệ");
        }

        var items = await _reviewRepository.FindByFoodIdWithUserAsync(foodId, ct);
        return items.Select(x => x.ToDto()).ToList();
    }
}
