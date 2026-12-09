using System.Text.RegularExpressions;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Mappings;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;

namespace Tomato.Application.Services.Implementations;

public sealed partial class CategoryService : ICategoryService
{
    private static readonly (string Name, string Slug, string Description, int OrderIndex)[] DefaultCategories =
    [
        ("Salad", "salad", "Fresh & crispy salads", 1),
        ("Rolls", "rolls", "Handcrafted rolls & wraps", 2),
        ("Deserts", "deserts", "Sweet treats & desserts", 3),
        ("Sandwich", "sandwich", "Gourmet sandwiches", 4),
        ("Cake", "cake", "Artisan cakes & pastries", 5),
        ("Pure Veg", "pure-veg", "100% plant-based dishes", 6),
        ("Pasta", "pasta", "Italian pasta & sauces", 7),
        ("Noodles", "noodles", "Hot noodle bowls & stir-fries", 8),
    ];

    private readonly ICategoryRepository _categoryRepository;
    private readonly IAuditLogRepository _auditLogRepository;

    public CategoryService(ICategoryRepository categoryRepository, IAuditLogRepository auditLogRepository)
    {
        _categoryRepository = categoryRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<IReadOnlyList<CategoryDto>> ListCategoriesAsync(bool activeOnly = false, CancellationToken ct = default)
    {
        var items = await _categoryRepository.FindAllOrderedAsync(activeOnly, ct);
        return items.Select(c => c.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<CategoryDto>> SeedDefaultsAsync(ActorContext actor, CancellationToken ct = default)
    {
        var existing = await _categoryRepository.FindAllOrderedAsync(false, ct);
        var existingNames = existing.Select(c => c.Name.ToLowerInvariant()).ToHashSet();
        var createdCount = 0;

        foreach (var cat in DefaultCategories)
        {
            if (existingNames.Contains(cat.Name.ToLowerInvariant()))
            {
                continue;
            }

            var now = DateTime.UtcNow;
            var category = new Category
            {
                Name = cat.Name,
                Slug = cat.Slug,
                Description = cat.Description,
                OrderIndex = cat.OrderIndex,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            };
            await _categoryRepository.CreateAsync(category, ct);
            createdCount++;
        }

        if (createdCount > 0 && actor.UserId.HasValue)
        {
            await _auditLogRepository.LogActionAsync(
                actor.UserId,
                actor.Role,
                "CATEGORY_SEED",
                "Category",
                "defaults",
                new { createdCount },
                ct);
        }

        var refreshed = await _categoryRepository.FindAllOrderedAsync(false, ct);
        return refreshed.Select(c => c.ToDto()).ToList();
    }

    public async Task<CategoryDto> CreateCategoryAsync(CreateCategoryRequest request, ActorContext actor, CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        if (string.IsNullOrEmpty(name))
        {
            throw new BusinessRuleException("Tên danh mục là bắt buộc");
        }

        var slug = string.IsNullOrWhiteSpace(request.Slug) ? ToSlug(name) : request.Slug.Trim();
        var duplicate = await _categoryRepository.FindByNameOrSlugAsync(name, slug, ct);
        if (duplicate is not null)
        {
            throw new ConflictException("Danh mục hoặc slug đã tồn tại");
        }

        var now = DateTime.UtcNow;
        var category = new Category
        {
            Name = name,
            Slug = slug,
            Description = request.Description?.Trim() ?? string.Empty,
            Image = request.Image?.Trim() ?? string.Empty,
            IsActive = request.IsActive ?? true,
            OrderIndex = request.OrderIndex ?? 0,
            CreatedAt = now,
            UpdatedAt = now
        };
        var created = await _categoryRepository.CreateAsync(category, ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "CATEGORY_CREATE",
            "Category",
            created.Id.ToString(),
            new { created.Name, created.Slug },
            ct);

        return created.ToDto();
    }

    public async Task<CategoryDto> UpdateCategoryAsync(int id, UpdateCategoryRequest request, ActorContext actor, CancellationToken ct = default)
    {
        if (id <= 0)
        {
            throw new BusinessRuleException("ID danh mục không hợp lệ");
        }

        var existing = await _categoryRepository.FindByIdAsync(id, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy danh mục");

        if (request.Name is not null)
        {
            var trimmed = request.Name.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                throw new BusinessRuleException("Tên danh mục không được rỗng");
            }
            existing.Name = trimmed;
        }

        if (!string.IsNullOrWhiteSpace(request.Slug))
        {
            existing.Slug = request.Slug.Trim();
        }
        if (request.Description is not null)
        {
            existing.Description = request.Description.Trim();
        }
        if (request.Image is not null)
        {
            existing.Image = request.Image.Trim();
        }
        if (request.IsActive.HasValue)
        {
            existing.IsActive = request.IsActive.Value;
        }
        if (request.OrderIndex.HasValue)
        {
            existing.OrderIndex = request.OrderIndex.Value;
        }
        existing.UpdatedAt = DateTime.UtcNow;

        var updated = await _categoryRepository.UpdateAsync(existing, ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "CATEGORY_UPDATE",
            "Category",
            id.ToString(),
            new { updated.Name, updated.Slug, updated.IsActive, updated.OrderIndex },
            ct);

        return updated.ToDto();
    }

    public async Task DeleteCategoryAsync(int id, ActorContext actor, CancellationToken ct = default)
    {
        if (id <= 0)
        {
            throw new BusinessRuleException("ID danh mục không hợp lệ");
        }

        var existing = await _categoryRepository.FindByIdAsync(id, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy danh mục");

        await _categoryRepository.DeleteAsync(existing, ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "CATEGORY_DELETE",
            "Category",
            id.ToString(),
            new { existing.Name },
            ct);
    }

    private static string ToSlug(string text)
    {
        var lower = text.Trim().ToLowerInvariant();
        return SlugRegex().Replace(lower, "-").Trim('-');
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex SlugRegex();
}
