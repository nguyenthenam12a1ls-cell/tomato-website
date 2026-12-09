using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed class CampaignRepository : ICampaignRepository
{
    private readonly TomatoDbContext _db;

    public CampaignRepository(TomatoDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Campaign>> FindAllOrderedAsync(CancellationToken ct = default)
    {
        return await _db.Campaigns.AsNoTracking().OrderByDescending(c => c.CreatedAt).ToListAsync(ct);
    }

    public async Task<Campaign?> FindBySlugAsync(string slug, CancellationToken ct = default)
    {
        return await _db.Campaigns.AsNoTracking().FirstOrDefaultAsync(c => c.Slug == slug, ct);
    }

    public async Task<Campaign?> FindByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.Campaigns.FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<Campaign> CreateAsync(Campaign campaign, CancellationToken ct = default)
    {
        await _db.Campaigns.AddAsync(campaign, ct);
        await _db.SaveChangesAsync(ct);
        return campaign;
    }

    public async Task<Campaign> UpdateAsync(Campaign campaign, CancellationToken ct = default)
    {
        _db.Campaigns.Update(campaign);
        await _db.SaveChangesAsync(ct);
        return campaign;
    }

    public async Task DeleteAsync(Campaign campaign, CancellationToken ct = default)
    {
        _db.Campaigns.Remove(campaign);
        await _db.SaveChangesAsync(ct);
    }
}
