using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Exceptions;

namespace Tomato.Application.Services.Implementations;

public sealed class CartService : ICartService
{
    private readonly ICartRepository _cartRepository;

    public CartService(ICartRepository cartRepository) => _cartRepository = cartRepository;

    public async Task AddToCartAsync(int userId, int foodId, CancellationToken ct = default)
    {
        await EnsureUserAndFoodValidAsync(userId, foodId, ct);
        var cart = await _cartRepository.GetOrCreateCartWithItemsAsync(userId, ct);
        await _cartRepository.IncrementItemAsync(cart.Id, foodId, ct);
    }

    public async Task RemoveFromCartAsync(int userId, int foodId, CancellationToken ct = default)
    {
        await EnsureUserAndFoodValidAsync(userId, foodId, ct);
        var cart = await _cartRepository.GetOrCreateCartWithItemsAsync(userId, ct);
        await _cartRepository.DecrementItemAsync(cart.Id, foodId, ct);
    }

    public async Task<IReadOnlyDictionary<string, int>> GetCartAsync(int userId, CancellationToken ct = default)
    {
        if (userId <= 0) throw new BusinessRuleException("ID không hợp lệ");
        if (!await _cartRepository.UserExistsAsync(userId, ct))
        {
            throw new EntityNotFoundException("Không tìm thấy user");
        }

        var cart = await _cartRepository.GetOrCreateCartWithItemsAsync(userId, ct);
        return cart.Items.ToDictionary(i => i.FoodId.ToString(), i => i.Quantity);
    }

    private async Task EnsureUserAndFoodValidAsync(int userId, int foodId, CancellationToken ct)
    {
        if (userId <= 0) throw new BusinessRuleException("ID không hợp lệ");
        if (!await _cartRepository.UserExistsAsync(userId, ct))
        {
            throw new EntityNotFoundException("Không tìm thấy user");
        }
        if (foodId <= 0) throw new BusinessRuleException("ID món ăn không hợp lệ");
    }
}
