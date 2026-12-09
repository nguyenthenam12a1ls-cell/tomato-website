using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Mappings;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Exceptions;

namespace Tomato.Application.Services.Implementations;

public sealed class WishlistService : IWishlistService
{
    private readonly IWishlistRepository _wishlistRepository;

    public WishlistService(IWishlistRepository wishlistRepository)
    {
        _wishlistRepository = wishlistRepository;
    }

    public async Task<WishlistToggleResult> ToggleWishlistAsync(int userId, int foodId, CancellationToken ct = default)
    {
        if (foodId <= 0)
        {
            throw new BusinessRuleException("foodId là bắt buộc");
        }

        var existing = await _wishlistRepository.FindByUserAndFoodAsync(userId, foodId, ct);
        if (existing is not null)
        {
            await _wishlistRepository.DeleteAsync(existing, ct);
            return new WishlistToggleResult(false, "Đã xóa khỏi danh sách yêu thích");
        }

        await _wishlistRepository.AddAsync(userId, foodId, ct);
        return new WishlistToggleResult(true, "Đã thêm vào danh sách yêu thích");
    }

    public async Task<IReadOnlyList<WishlistItemDto>> GetMyWishlistAsync(int userId, CancellationToken ct = default)
    {
        var items = await _wishlistRepository.FindByUserIdWithFoodAsync(userId, ct);
        return items.Select(x => x.ToDto()).ToList();
    }
}
