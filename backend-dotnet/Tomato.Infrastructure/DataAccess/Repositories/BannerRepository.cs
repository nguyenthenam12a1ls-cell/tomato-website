using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed class BannerRepository : IBannerRepository
{
    private readonly TomatoDbContext _db;

    public BannerRepository(TomatoDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Banner>> FindActiveOrderedAsync(CancellationToken ct = default)
    {
        return await _db.Banners.AsNoTracking()
            .Where(b => b.IsActive)
            .OrderBy(b => b.OrderIndex).ThenByDescending(b => b.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Banner>> FindAllOrderedAsync(CancellationToken ct = default)
    {
        return await _db.Banners.AsNoTracking()
            .OrderBy(b => b.OrderIndex).ThenByDescending(b => b.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<Banner?> FindByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.Banners.FirstOrDefaultAsync(b => b.Id == id, ct);
    }

    public async Task<Banner> CreateAsync(Banner banner, CancellationToken ct = default)
    {
        await _db.Banners.AddAsync(banner, ct);
        await _db.SaveChangesAsync(ct);
        return banner;
    }

    public async Task<Banner> UpdateAsync(Banner banner, CancellationToken ct = default)
    {
        _db.Banners.Update(banner);
        await _db.SaveChangesAsync(ct);
        return banner;
    }

    public async Task DeleteAsync(Banner banner, CancellationToken ct = default)
    {
        _db.Banners.Remove(banner);
        await _db.SaveChangesAsync(ct);
    }
}
