using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed class VoucherRepository : IVoucherRepository
{
    private readonly TomatoDbContext _db;

    public VoucherRepository(TomatoDbContext db)
    {
        _db = db;
    }

    public async Task<Voucher?> FindByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.Vouchers.FirstOrDefaultAsync(v => v.Id == id, ct);
    }

    public async Task<Voucher?> FindByCodeAsync(string code, CancellationToken ct = default)
    {
        return await _db.Vouchers.AsNoTracking().FirstOrDefaultAsync(v => v.Code == code.ToUpperInvariant(), ct);
    }

    public async Task<IReadOnlyList<Voucher>> FindActiveAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        return await _db.Vouchers
            .AsNoTracking()
            .Where(v => v.IsActive && v.ExpiresAt > now)
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Voucher>> FindAllAdminAsync(CancellationToken ct = default)
    {
        return await _db.Vouchers.AsNoTracking().OrderByDescending(v => v.CreatedAt).ToListAsync(ct);
    }

    public async Task<Voucher> CreateAsync(Voucher voucher, CancellationToken ct = default)
    {
        await _db.Vouchers.AddAsync(voucher, ct);
        await _db.SaveChangesAsync(ct);
        return voucher;
    }

    public async Task<Voucher> UpdateAsync(Voucher voucher, CancellationToken ct = default)
    {
        _db.Vouchers.Update(voucher);
        await _db.SaveChangesAsync(ct);
        return voucher;
    }

    public async Task DeleteAsync(Voucher voucher, CancellationToken ct = default)
    {
        _db.Vouchers.Remove(voucher);
        await _db.SaveChangesAsync(ct);
    }
}
