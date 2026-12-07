using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface ICartService
{
    Task AddToCartAsync(int userId, int foodId, CancellationToken ct = default);
    Task RemoveFromCartAsync(int userId, int foodId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<string, int>> GetCartAsync(int userId, CancellationToken ct = default);
}
