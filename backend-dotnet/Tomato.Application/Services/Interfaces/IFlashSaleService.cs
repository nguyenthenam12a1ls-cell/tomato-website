using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface IFlashSaleService
{
    Task<FlashSaleRotationResult> EnsureActiveFlashSalesAsync(int count = 8, int durationHours = 8, CancellationToken ct = default);
    Task<FlashSaleRotationResult> RotateRandomFlashSalesAsync(int count = 8, int durationHours = 8, ActorContext? actor = null, CancellationToken ct = default);
    Task<IReadOnlyList<FlashSaleDto>> GetActiveFlashSalesAsync(CancellationToken ct = default);
    Task<FlashSaleDto> CreateFlashSaleAsync(CreateFlashSaleRequest request, ActorContext actor, CancellationToken ct = default);
    Task DeleteFlashSaleAsync(int id, ActorContext actor, CancellationToken ct = default);
}
