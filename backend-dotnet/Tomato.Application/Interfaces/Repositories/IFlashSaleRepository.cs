using Tomato.Application.DTOs.Responses;
using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public interface IFlashSaleRepository
{
    Task<IReadOnlyList<FlashSale>> FindActiveWithFoodAsync(CancellationToken ct = default);
    Task<Food?> FindFoodByIdAsync(int foodId, CancellationToken ct = default);
    Task<IReadOnlyList<Food>> FindAvailableFoodsAsync(CancellationToken ct = default);
    Task<FlashSale> CreateWithFoodAsync(FlashSale flashSale, CancellationToken ct = default);
    Task<IReadOnlyList<FlashSale>> ReplaceActiveBatchAsync(IReadOnlyList<FlashSale> entries, CancellationToken ct = default);
    Task<FlashSale?> FindByIdAsync(int id, CancellationToken ct = default);
    Task DeleteAsync(FlashSale flashSale, CancellationToken ct = default);
}
