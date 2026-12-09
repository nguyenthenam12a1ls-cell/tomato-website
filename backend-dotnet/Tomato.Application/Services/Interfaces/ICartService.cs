using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface ICartService
{
    Task AddToCartAsync(int userId, CartItemMutationRequest request, CancellationToken ct = default);
    Task RemoveFromCartAsync(int userId, CartItemMutationRequest request, CancellationToken ct = default);
    Task<CartResponse> GetCartAsync(int userId, CancellationToken ct = default);
}
