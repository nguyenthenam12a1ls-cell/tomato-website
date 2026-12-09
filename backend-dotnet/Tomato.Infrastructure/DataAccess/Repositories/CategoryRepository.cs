using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed class CategoryRepository : ICategoryRepository
{
    private readonly TomatoDbContext _db;

    public CategoryRepository(TomatoDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Category>> FindAllOrderedAsync(bool onlyActive = false, CancellationToken ct = default)
    {
        var query = _db.Categories.AsNoTracking();
        if (onlyActive)
        {
            query = query.Where(c => c.IsActive);
        }

        return await query
            .OrderBy(c => c.OrderIndex)
            .ThenBy(c => c.Id)
            .ToListAsync(ct);
    }

    public async Task<Category?> FindByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.Categories.FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<Category?> FindByNameOrSlugAsync(string name, string slug, CancellationToken ct = default)
    {
        return await _db.Categories.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Name == name || c.Slug == slug, ct);
    }

    public async Task<Category> CreateAsync(Category category, CancellationToken ct = default)
    {
        await _db.Categories.AddAsync(category, ct);
        await _db.SaveChangesAsync(ct);
        return category;
    }

    public async Task<Category> UpdateAsync(Category category, CancellationToken ct = default)
    {
        _db.Categories.Update(category);
        await _db.SaveChangesAsync(ct);
        return category;
    }

    public async Task DeleteAsync(Category category, CancellationToken ct = default)
    {
        _db.Categories.Remove(category);
        await _db.SaveChangesAsync(ct);
    }
}
