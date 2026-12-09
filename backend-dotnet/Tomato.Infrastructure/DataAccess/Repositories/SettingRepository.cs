using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed class SettingRepository : ISettingRepository
{
    private readonly TomatoDbContext _db;

    public SettingRepository(TomatoDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<SystemSetting>> FindAllAsync(CancellationToken ct = default)
    {
        return await _db.SystemSettings.AsNoTracking().OrderBy(s => s.Key).ToListAsync(ct);
    }

    public async Task<SystemSetting> UpsertSettingAsync(string key, string value, string description, CancellationToken ct = default)
    {
        var existing = await _db.SystemSettings.FirstOrDefaultAsync(s => s.Key == key, ct);
        var now = DateTime.UtcNow;

        if (existing is null)
        {
            existing = new SystemSetting
            {
                Key = key,
                Value = value,
                Description = description,
                UpdatedAt = now
            };
            await _db.SystemSettings.AddAsync(existing, ct);
        }
        else
        {
            existing.Value = value;
            if (!string.IsNullOrEmpty(description))
            {
                existing.Description = description;
            }
            existing.UpdatedAt = now;
        }

        await _db.SaveChangesAsync(ct);
        return existing;
    }
}
