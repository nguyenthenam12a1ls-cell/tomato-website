using System.Text.Json;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.ExternalServices;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Mappings;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;

namespace Tomato.Application.Services.Implementations;

public sealed class FoodService : IFoodService
{
    private static readonly JsonSerializerOptions CacheJsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IFoodRepository _foodRepository;
    private readonly IRestaurantRepository _restaurantRepository;
    private readonly IFlashSaleService _flashSaleService;
    private readonly IFileStorageService _fileStorage;
    private readonly ICacheService _cache;
    private readonly IAuditLogRepository _auditLogRepository;

    public FoodService(
        IFoodRepository foodRepository,
        IRestaurantRepository restaurantRepository,
        IFlashSaleService flashSaleService,
        IFileStorageService fileStorage,
        ICacheService cache,
        IAuditLogRepository auditLogRepository)
    {
        _foodRepository = foodRepository;
        _restaurantRepository = restaurantRepository;
        _flashSaleService = flashSaleService;
        _fileStorage = fileStorage;
        _cache = cache;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<FoodDto> CreateFoodAsync(
        AddFoodRequest request,
        UploadedFilePayload? imageFile,
        ActorContext actor,
        CancellationToken ct = default)
    {
        if (imageFile is null)
        {
            throw new BusinessRuleException("Ảnh món ăn là bắt buộc");
        }

        if (double.IsNaN(request.Price) || request.Price < 0)
        {
            throw new BusinessRuleException("Giá món ăn không hợp lệ");
        }

        if (request.RestaurantId.HasValue)
        {
            if (request.RestaurantId.Value <= 0 || await _restaurantRepository.FindByIdAsync(request.RestaurantId.Value, ct) is null)
            {
                throw new EntityNotFoundException("Không tìm thấy nhà hàng liên kết");
            }
        }

        var savedImage = await _fileStorage.SaveFileAsync(imageFile.Content, imageFile.FileName, null, ct);
        var now = DateTime.UtcNow;

        var food = new Food
        {
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            Price = request.Price,
            Category = request.Category.Trim(),
            Image = savedImage,
            RestaurantId = request.RestaurantId,
            SpicyLevel = request.SpicyLevel ?? 0,
            IsVegetarian = request.IsVegetarian ?? false,
            Calories = request.Calories ?? 0,
            StockQuantity = Math.Max(0, request.StockQuantity ?? 100),
            IsAvailable = request.IsAvailable ?? true,
            DietaryTags = JsonArrayHelper.NormalizeTagStorageString(request.DietaryTags),
            Allergens = JsonArrayHelper.NormalizeTagStorageString(request.Allergens),
            CreatedAt = now,
            UpdatedAt = now
        };

        var created = await _foodRepository.CreateAsync(food, ct);
        var detailed = await _foodRepository.FindByIdWithDetailsAsync(created.Id, ct) ?? created;

        await _cache.RemoveAsync(CacheKeys.FoodsAll, ct);
        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "FOOD_CREATE",
            "Food",
            detailed.Id.ToString(),
            new { detailed.Name, detailed.Category, detailed.Price },
            ct);

        return detailed.ToFoodDto(now);
    }

    public async Task<FoodListResult> GetFoodsAsync(FoodQueryRequest query, CancellationToken ct = default)
    {
        try
        {
            await _flashSaleService.EnsureActiveFlashSalesAsync(
                FlashSaleDefaults.BatchSize,
                FlashSaleDefaults.DurationHours,
                ct);
        }
        catch
        {
            // Keep catalog resilient if auto-rotation fails transiently
        }

        List<FoodDto>? serialized = null;
        var cachedJson = await _cache.GetStringAsync(CacheKeys.FoodsAll, ct);
        if (!string.IsNullOrWhiteSpace(cachedJson))
        {
            try
            {
                serialized = JsonSerializer.Deserialize<List<FoodDto>>(cachedJson, CacheJsonOptions);
            }
            catch
            {
                serialized = null;
            }
        }

        if (serialized is null)
        {
            var foods = await _foodRepository.FindAllWithDetailsAsync(ct);
            var utcNow = DateTime.UtcNow;
            serialized = foods.Select(f => f.ToFoodDto(utcNow)).ToList();
            await _cache.SetStringAsync(
                CacheKeys.FoodsAll,
                JsonSerializer.Serialize(serialized, CacheJsonOptions),
                TimeSpan.FromMinutes(10),
                ct);
        }

        IEnumerable<FoodDto> filtered = serialized;

        if (!string.IsNullOrWhiteSpace(query.Category) &&
            !string.Equals(query.Category, "All", StringComparison.OrdinalIgnoreCase))
        {
            filtered = filtered.Where(f => f.Category == query.Category);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var q = query.Search.Trim();
            filtered = filtered.Where(f =>
                f.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                f.Description.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                f.Category.Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        var filteredList = filtered.ToList();

        if (query.Page.HasValue || query.Limit.HasValue)
        {
            var currentPage = Math.Max(1, query.Page ?? 1);
            var pageSize = Math.Clamp(query.Limit ?? 20, 1, 100);
            var total = filteredList.Count;
            var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            var items = filteredList.Skip((currentPage - 1) * pageSize).Take(pageSize).ToList();

            return new FoodListResult(items, new PaginationMeta
            {
                Page = currentPage,
                Limit = pageSize,
                Total = total,
                TotalPages = totalPages
            });
        }

        return new FoodListResult(filteredList, null);
    }

    public async Task<FoodDto> GetFoodByIdAsync(int foodId, CancellationToken ct = default)
    {
        if (foodId <= 0)
        {
            throw new BusinessRuleException("ID món ăn không hợp lệ");
        }

        var food = await _foodRepository.FindByIdWithDetailsAsync(foodId, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy món ăn");

        return food.ToFoodDto();
    }

    public async Task<FoodDto> UpdateFoodAsync(
        UpdateFoodRequest request,
        UploadedFilePayload? imageFile,
        ActorContext actor,
        CancellationToken ct = default)
    {
        if (!request.Id.HasValue || request.Id.Value <= 0)
        {
            throw new EntityNotFoundException("ID món ăn không hợp lệ");
        }

        var existing = await _foodRepository.FindByIdAsync(request.Id.Value, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy món ăn để cập nhật");

        if (imageFile is not null)
        {
            var savedImage = await _fileStorage.SaveFileAsync(imageFile.Content, imageFile.FileName, null, ct);
            if (!string.IsNullOrWhiteSpace(existing.Image) && !string.Equals(savedImage, existing.Image, StringComparison.Ordinal))
            {
                _fileStorage.DeleteFile(existing.Image);
            }
            existing.Image = savedImage;
        }

        if (request.Name is not null) existing.Name = request.Name.Trim();
        if (request.Description is not null) existing.Description = request.Description.Trim();
        if (request.Price.HasValue) existing.Price = request.Price.Value;
        if (request.Category is not null) existing.Category = request.Category.Trim();

        if (request.RestaurantId is not null)
        {
            if (int.TryParse(request.RestaurantId, out var restId) && restId > 0)
            {
                if (await _restaurantRepository.FindByIdAsync(restId, ct) is null)
                {
                    throw new EntityNotFoundException("Không tìm thấy nhà hàng liên kết");
                }
                existing.RestaurantId = restId;
            }
            else
            {
                existing.RestaurantId = null;
            }
        }

        if (request.SpicyLevel.HasValue) existing.SpicyLevel = request.SpicyLevel.Value;
        if (request.IsVegetarian.HasValue) existing.IsVegetarian = request.IsVegetarian.Value;
        if (request.Calories.HasValue) existing.Calories = request.Calories.Value;
        if (request.StockQuantity.HasValue) existing.StockQuantity = Math.Max(0, request.StockQuantity.Value);
        if (request.IsAvailable.HasValue) existing.IsAvailable = request.IsAvailable.Value;
        if (request.DietaryTags is not null) existing.DietaryTags = JsonArrayHelper.NormalizeTagStorageString(request.DietaryTags);
        if (request.Allergens is not null) existing.Allergens = JsonArrayHelper.NormalizeTagStorageString(request.Allergens);

        existing.UpdatedAt = DateTime.UtcNow;

        await _foodRepository.UpdateAsync(existing, ct);
        await _cache.RemoveAsync(CacheKeys.FoodsAll, ct);
        await _cache.RemoveAsync(CacheKeys.FoodDetail(existing.Id), ct);
        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "FOOD_UPDATE",
            "Food",
            existing.Id.ToString(),
            new { existing.Name },
            ct);

        var reloaded = await _foodRepository.FindByIdWithDetailsAsync(existing.Id, ct) ?? existing;
        return reloaded.ToFoodDto();
    }

    public async Task<FoodDto> DeleteFoodAsync(int foodId, ActorContext actor, CancellationToken ct = default)
    {
        if (foodId <= 0)
        {
            throw new BusinessRuleException("ID món ăn không hợp lệ");
        }

        var existing = await _foodRepository.FindByIdWithDetailsAsync(foodId, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy món ăn để xóa");

        var dto = existing.ToFoodDto();
        _fileStorage.DeleteFile(existing.Image);
        await _foodRepository.DeleteAsync(existing, ct);

        await _cache.RemoveAsync(CacheKeys.FoodsAll, ct);
        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "FOOD_DELETE",
            "Food",
            foodId.ToString(),
            new { dto.Name },
            ct);

        return dto;
    }
}
