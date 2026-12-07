using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface IVoucherService
{
    Task<VoucherDto> CreateVoucherAsync(CreateVoucherRequest request, ActorContext actor, CancellationToken ct = default);
    Task<ApplyVoucherResponseDto> ApplyVoucherAsync(string code, double orderAmount, CancellationToken ct = default);
    Task<IReadOnlyList<VoucherDto>> ListActiveVouchersAsync(CancellationToken ct = default);
    Task<IReadOnlyList<VoucherDto>> ListAllForAdminAsync(CancellationToken ct = default);
    Task<VoucherDto> UpdateVoucherAsync(int id, UpdateVoucherRequest request, ActorContext actor, CancellationToken ct = default);
    Task<VoucherDto> ToggleVoucherStatusAsync(int id, ActorContext actor, CancellationToken ct = default);
    Task DeleteVoucherAsync(int id, ActorContext actor, CancellationToken ct = default);
}
