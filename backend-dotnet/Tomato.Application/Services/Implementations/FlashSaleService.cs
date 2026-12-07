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

public sealed class FlashSaleService : IFlashSaleService
{
    private static readonly SemaphoreSlim RotationLock = new(1, 1);

    private readonly IFlashSaleRepository _flashSaleRepository;
    private readonly ICacheService _cache;
    private readonly IAuditLogRepository _auditLogRepository;

    public FlashSaleService(
        IFlashSaleRepository flashSaleRepository,
        ICacheService cache,
        IAuditLogRepository auditLogRepository)
    {
        _flashSaleRepository = flashSaleRepository;
        _cache = cache;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<FlashSaleRotationResult> EnsureActiveFlashSalesAsync(
        int count = FlashSaleDefaults.BatchSize,
        int durationHours = FlashSaleDefaults.DurationHours,
        CancellationToken ct = default)
    {
        var active = await _flashSaleRepository.FindActiveWithFoodAsync(ct);
        if (active.Count > 0)
        {
            return new FlashSaleRotationResult(active.Select(x => x.ToDto()).ToList(), false);
        }

        await RotationLock.WaitAsync(ct);
        try
        {
            // Double-check after acquiring lock to prevent concurrent double rotation
            active = await _flashSaleRepository.FindActiveWithFoodAsync(ct);
            if (active.Count > 0)
            {
                return new FlashSaleRotationResult(active.Select(x => x.ToDto()).ToList(), false);
            }

            return await RotateInternalAsync(count, durationHours, null, ct);
        }
        finally
        {
            RotationLock.Release();
        }
    }

    public async Task<FlashSaleRotationResult> RotateRandomFlashSalesAsync(
        int count = FlashSaleDefaults.BatchSize,
        int durationHours = FlashSaleDefaults.DurationHours,
        ActorContext? actor = null,
        CancellationToken ct = default)
    {
        await RotationLock.WaitAsync(ct);
        try
        {
            return await RotateInternalAsync(count, durationHours, actor, ct);
        }
        finally
        {
            RotationLock.Release();
        }
    }

    public async Task<IReadOnlyList<FlashSaleDto>> GetActiveFlashSalesAsync(CancellationToken ct = default)
    {
        var result = await EnsureActiveFlashSalesAsync(
            FlashSaleDefaults.BatchSize,
            FlashSaleDefaults.DurationHours,
            ct);
        return result.FlashSales;
    }

    public async Task<FlashSaleDto> CreateFlashSaleAsync(
        CreateFlashSaleRequest request,
        ActorContext actor,
        CancellationToken ct = default)
    {
        if (request.FoodId <= 0 || request.DiscountPercent <= 0 || request.SalePrice <= 0)
        {
            throw new BusinessRuleException("Vui lòng điền đầy đủ thông tin Flash Sale");
        }

        var endsAtUtc = request.EndsAt.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(request.EndsAt, DateTimeKind.Utc)
            : request.EndsAt.ToUniversalTime();

        if (endsAtUtc <= DateTime.UtcNow)
        {
            throw new BusinessRuleException("Ngày kết thúc Flash Sale phải ở tương lai");
        }

        var food = await _flashSaleRepository.FindFoodByIdAsync(request.FoodId, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy món ăn");

        var created = await _flashSaleRepository.CreateWithFoodAsync(new FlashSale
        {
            FoodId = food.Id,
            DiscountPercent = request.DiscountPercent,
            SalePrice = request.SalePrice,
            EndsAt = endsAtUtc,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        }, ct);

        await _cache.RemoveAsync(CacheKeys.FoodsAll, ct);
        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "FLASH_SALE_CREATE",
            "FlashSale",
            created.Id.ToString(),
            new { created.FoodId, created.DiscountPercent },
            ct);

        return created.ToDto();
    }

    public async Task DeleteFlashSaleAsync(int id, ActorContext actor, CancellationToken ct = default)
    {
        if (id <= 0)
        {
            throw new BusinessRuleException("ID không hợp lệ");
        }

        var existing = await _flashSaleRepository.FindByIdAsync(id, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy Flash Sale");

        await _flashSaleRepository.DeleteAsync(existing, ct);
        await _cache.RemoveAsync(CacheKeys.FoodsAll, ct);
        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "FLASH_SALE_DELETE",
            "FlashSale",
            id.ToString(),
            null,
            ct);
    }

    private async Task<FlashSaleRotationResult> RotateInternalAsync(
        int count,
        int durationHours,
        ActorContext? actor,
        CancellationToken ct)
    {
        var foods = await _flashSaleRepository.FindAvailableFoodsAsync(ct);
        if (foods.Count == 0)
        {
            return new FlashSaleRotationResult([], false);
        }

        var shuffled = Shuffle(foods);
        var picked = shuffled.Take(Math.Min(count, shuffled.Count)).ToList();
        var now = DateTime.UtcNow;
        var endsAt = now.AddHours(durationHours);

        var entries = picked.Select(food =>
        {
            var discountPercent = FlashSaleDefaults.DiscountPool[
                Random.Shared.Next(FlashSaleDefaults.DiscountPool.Length)];
            var salePrice = Math.Round(food.Price * (1.0 - discountPercent / 100.0), 2, MidpointRounding.AwayFromZero);

            return new FlashSale
            {
                FoodId = food.Id,
                DiscountPercent = discountPercent,
                SalePrice = salePrice,
                EndsAt = endsAt,
                IsActive = true,
                CreatedAt = now
            };
        }).ToList();

        var createdSales = await _flashSaleRepository.ReplaceActiveBatchAsync(entries, ct);
        await _cache.RemoveAsync(CacheKeys.FoodsAll, ct);

        if (actor is not null)
        {
            await _auditLogRepository.LogActionAsync(
                actor.UserId,
                actor.Role,
                "FLASH_SALE_ROTATE",
                "FlashSale",
                "auto-8h",
                new { count = createdSales.Count, durationHours },
                ct);
        }

        return new FlashSaleRotationResult(
            createdSales.Select(x => x.ToDto()).ToList(),
            true,
            endsAt);
    }

    private static List<Food> Shuffle(IReadOnlyList<Food> items)
    {
        var arr = items.ToList();
        for (var i = arr.Count - 1; i > 0; i--)
        {
            var j = Random.Shared.Next(i + 1);
            (arr[i], arr[j]) = (arr[j], arr[i]);
        }
        return arr;
    }
}
