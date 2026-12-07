using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface IWishlistService
{
    Task<WishlistToggleResult> ToggleWishlistAsync(int userId, int foodId, CancellationToken ct = default);
    Task<IReadOnlyList<WishlistItemDto>> GetMyWishlistAsync(int userId, CancellationToken ct = default);
}
