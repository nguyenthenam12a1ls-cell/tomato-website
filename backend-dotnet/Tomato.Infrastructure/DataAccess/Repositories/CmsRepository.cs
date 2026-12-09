using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed class CmsRepository : ICmsRepository
{
    private readonly TomatoDbContext _db;

    public CmsRepository(TomatoDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<CmsPage>> FindAllPagesAsync(CancellationToken ct = default)
    {
        return await _db.CmsPages.AsNoTracking().OrderBy(p => p.Id).ToListAsync(ct);
    }

    public async Task<CmsPage?> FindPageBySlugAsync(string slug, CancellationToken ct = default)
    {
        return await _db.CmsPages.AsNoTracking().FirstOrDefaultAsync(p => p.Slug == slug, ct);
    }

    public async Task<CmsPage?> FindPageByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.CmsPages.FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<CmsPage> CreatePageAsync(CmsPage page, CancellationToken ct = default)
    {
        await _db.CmsPages.AddAsync(page, ct);
        await _db.SaveChangesAsync(ct);
        return page;
    }

    public async Task<CmsPage> UpdatePageAsync(CmsPage page, CancellationToken ct = default)
    {
        _db.CmsPages.Update(page);
        await _db.SaveChangesAsync(ct);
        return page;
    }

    public async Task DeletePageAsync(CmsPage page, CancellationToken ct = default)
    {
        _db.CmsPages.Remove(page);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<HomeSection>> FindAllSectionsAsync(CancellationToken ct = default)
    {
        return await _db.HomeSections.AsNoTracking().OrderBy(s => s.OrderIndex).ThenBy(s => s.Id).ToListAsync(ct);
    }

    public async Task<HomeSection> UpsertSectionAsync(string sectionKey, string title, string subtitle, string configJson, bool isVisible, int orderIndex, CancellationToken ct = default)
    {
        var existing = await _db.HomeSections.FirstOrDefaultAsync(s => s.SectionKey == sectionKey, ct);
        var now = DateTime.UtcNow;

        if (existing is null)
        {
            existing = new HomeSection
            {
                SectionKey = sectionKey,
                Title = title,
                Subtitle = subtitle,
                ConfigJson = configJson,
                IsVisible = isVisible,
                OrderIndex = orderIndex,
                UpdatedAt = now
            };
            await _db.HomeSections.AddAsync(existing, ct);
        }
        else
        {
            existing.Title = title;
            existing.Subtitle = subtitle;
            existing.ConfigJson = configJson;
            existing.IsVisible = isVisible;
            existing.OrderIndex = orderIndex;
            existing.UpdatedAt = now;
        }

        await _db.SaveChangesAsync(ct);
        return existing;
    }

    public async Task UpdateSectionOrdersAsync(IReadOnlyList<(int Id, int OrderIndex)> items, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        foreach (var (id, orderIndex) in items)
        {
            await _db.HomeSections
                .Where(s => s.Id == id)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(s => s.OrderIndex, orderIndex)
                    .SetProperty(s => s.UpdatedAt, now), ct);
        }
    }

    public async Task<IReadOnlyList<FaqItem>> FindAllFaqsAsync(CancellationToken ct = default)
    {
        return await _db.FaqItems.AsNoTracking().OrderBy(f => f.OrderIndex).ThenBy(f => f.Id).ToListAsync(ct);
    }

    public async Task<FaqItem?> FindFaqByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.FaqItems.FirstOrDefaultAsync(f => f.Id == id, ct);
    }

    public async Task<FaqItem> CreateFaqAsync(FaqItem faq, CancellationToken ct = default)
    {
        await _db.FaqItems.AddAsync(faq, ct);
        await _db.SaveChangesAsync(ct);
        return faq;
    }

    public async Task<FaqItem> UpdateFaqAsync(FaqItem faq, CancellationToken ct = default)
    {
        _db.FaqItems.Update(faq);
        await _db.SaveChangesAsync(ct);
        return faq;
    }

    public async Task DeleteFaqAsync(FaqItem faq, CancellationToken ct = default)
    {
        _db.FaqItems.Remove(faq);
        await _db.SaveChangesAsync(ct);
    }
}
