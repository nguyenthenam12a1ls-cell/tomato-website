using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public interface IVoucherRepository
{
    Task<Voucher?> FindByIdAsync(int id, CancellationToken ct = default);
    Task<Voucher?> FindByCodeAsync(string code, CancellationToken ct = default);
    Task<IReadOnlyList<Voucher>> FindActiveAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Voucher>> FindAllAdminAsync(CancellationToken ct = default);
    Task<Voucher> CreateAsync(Voucher voucher, CancellationToken ct = default);
    Task<Voucher> UpdateAsync(Voucher voucher, CancellationToken ct = default);
    Task DeleteAsync(Voucher voucher, CancellationToken ct = default);
}
