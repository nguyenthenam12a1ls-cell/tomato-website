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

public sealed class MerchantService : IMerchantService
{
    private static readonly HashSet<string> ValidOrderStatuses = new(StringComparer.Ordinal)
    {
        OrderStatuses.Processing,
        OrderStatuses.OutForDelivery,
        OrderStatuses.Delivered,
        OrderStatuses.Cancelled
    };

    private readonly IMerchantRepository _merchantRepository;
    private readonly IFoodService _foodService;
    private readonly IFileStorageService _fileStorage;
    private readonly ICacheService _cache;
    private readonly IAuditLogRepository _auditLogRepository;

    public MerchantService(IMerchantRepository merchantRepository, IFoodService foodService, IFileStorageService fileStorage, ICacheService cache, IAuditLogRepository auditLogRepository)
    {
        _merchantRepository = merchantRepository;
        _foodService = foodService;
        _fileStorage = fileStorage;
        _cache = cache;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<MerchantProfileResponseDto> GetProfileAsync(int userId, int restaurantId, CancellationToken ct = default)
    {
        var user = await _merchantRepository.FindUserSummaryAsync(userId);
        var restaurant = await _merchantRepository.FindRestaurantByIdAsync(restaurantId, ct)
            ?? throw new ForbiddenAccessException("Tài khoản đối tác chưa được liên kết với nhà hàng nào");

        var userSummary = user is null
            ? null
            : new MerchantUserSummaryDto(user.Id, user.Name, user.Email, user.Avatar, user.Phone, user.Role, user.Status);

        return new MerchantProfileResponseDto(userSummary, restaurant.ToDto());
    }

    public async Task<RestaurantDto> UpdateRestaurantAsync(int actorUserId, int restaurantId, UpdateMerchantRestaurantRequest request, UploadedFilePayload? imageFile, UploadedFilePayload? logoFile, CancellationToken ct = default)
    {
        var restaurant = await _merchantRepository.FindRestaurantByIdAsync(restaurantId, ct)
            ?? throw new ForbiddenAccessException("Tài khoản đối tác chưa được liên kết với nhà hàng nào");

        if (request.Name is not null)
        {
            restaurant.Name = request.Name.Trim();
        }
        if (request.Description is not null)
        {
            restaurant.Description = request.Description.Trim();
        }
        if (request.Address is not null)
        {
            restaurant.Address = request.Address.Trim();
        }
        if (request.Province is not null)
        {
            restaurant.Province = request.Province.Trim();
        }
        if (request.District is not null)
        {
            restaurant.District = request.District.Trim();
        }
        if (request.Hours is not null)
        {
            restaurant.Hours = request.Hours.Trim();
        }
        if (request.DeliveryTime is not null)
        {
            restaurant.DeliveryTime = request.DeliveryTime.Trim();
        }
        if (request.DeliveryFee is not null)
        {
            restaurant.DeliveryFee = request.DeliveryFee.Trim();
        }
        if (request.CategoryMapping is not null)
        {
            restaurant.CategoryMapping = request.CategoryMapping.Trim();
        }
        if (request.Tags is not null)
        {
            restaurant.Tags = JsonArrayHelper.NormalizeTagStorageString(request.Tags);
        }
        if (request.IsOpen.HasValue)
        {
            restaurant.IsOpen = request.IsOpen.Value;
        }
        if (request.Latitude.HasValue && !double.IsNaN(request.Latitude.Value))
        {
            restaurant.Latitude = request.Latitude.Value;
        }
        if (request.Longitude.HasValue && !double.IsNaN(request.Longitude.Value))
        {
            restaurant.Longitude = request.Longitude.Value;
        }

        if (imageFile is not null)
        {
            if (!string.IsNullOrWhiteSpace(restaurant.Image) && !restaurant.Image.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                _fileStorage.DeleteFile(restaurant.Image);
            }
            restaurant.Image = await _fileStorage.SaveFileAsync(imageFile.Content, imageFile.FileName, null, ct);
        }

        if (logoFile is not null)
        {
            if (!string.IsNullOrWhiteSpace(restaurant.Logo) && !restaurant.Logo.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                _fileStorage.DeleteFile(restaurant.Logo);
            }
            restaurant.Logo = await _fileStorage.SaveFileAsync(logoFile.Content, logoFile.FileName, null, ct);
        }

        restaurant.UpdatedAt = DateTime.UtcNow;
        var updated = await _merchantRepository.UpdateRestaurantAsync(restaurant, ct);
        await _cache.RemoveAsync(CacheKeys.RestaurantsAll, ct);

        await _auditLogRepository.LogActionAsync(
            actorUserId,
            UserRoles.Merchant,
            "MERCHANT_RESTAURANT_UPDATE",
            "Restaurant",
            restaurantId.ToString(),
            new { updated.Name, updated.IsOpen },
            ct);

        return updated.ToDto();
    }

    public async Task<IReadOnlyList<MerchantFoodDto>> ListFoodsAsync(int restaurantId, CancellationToken ct = default)
    {
        var rows = await _merchantRepository.FindFoodsByRestaurantAsync(restaurantId, ct);
        var now = DateTime.UtcNow;

        return rows.Select(item =>
        {
            var baseDto = item.Food.ToFoodDto(now);
            var merchantFoodReviewCountDto = new MerchantFoodReviewCountDto(item.ReviewsCount);
            return new MerchantFoodDto(
                baseDto.Id,
                baseDto.Name,
                baseDto.Description,
                baseDto.Price,
                baseDto.Image,
                baseDto.Category,
                baseDto.RestaurantId,
                baseDto.SpicyLevel,
                baseDto.IsVegetarian,
                baseDto.Calories,
                baseDto.DietaryTags,
                baseDto.Allergens,
                baseDto.StockQuantity,
                baseDto.IsAvailable,
                baseDto.CreatedAt,
                baseDto.UpdatedAt,
                baseDto.FlashSales,
                baseDto.ActiveFlashSale,
                baseDto.EffectivePrice,
                baseDto.DiscountPercent,
                merchantFoodReviewCountDto);
        }).ToList();
    }

    public async Task<FoodDto> CreateFoodAsync(int actorUserId, int restaurantId, AddFoodRequest request, UploadedFilePayload? imageFile, CancellationToken ct = default)
    {
        request.RestaurantId = restaurantId;
        var actorContext = new ActorContext(actorUserId, UserRoles.Merchant);
        var created = await _foodService.CreateFoodAsync(
            request,
            imageFile,
            actorContext,
            ct);

        await _auditLogRepository.LogActionAsync(
            actorUserId,
            UserRoles.Merchant,
            "MERCHANT_FOOD_CREATE",
            "Food",
            created.Id.ToString(),
            new { restaurantId, created.Name },
            ct);

        return created;
    }

    public async Task<FoodDto> UpdateFoodAsync(int actorUserId, int restaurantId, int foodId, UpdateFoodRequest request, UploadedFilePayload? imageFile, CancellationToken ct = default)
    {
        var ownedFood = await AssertFoodOwnershipAsync(foodId, restaurantId, ct);

        request.Id = ownedFood.Id;
        request.RestaurantId = restaurantId.ToString();
        var actorContext = new ActorContext(actorUserId, UserRoles.Merchant);

        var updated = await _foodService.UpdateFoodAsync(
            request,
            imageFile,
            actorContext,
            ct);

        await _auditLogRepository.LogActionAsync(
            actorUserId,
            UserRoles.Merchant,
            "MERCHANT_FOOD_UPDATE",
            "Food",
            ownedFood.Id.ToString(),
            new { restaurantId, updated.Name },
            ct);

        return updated;
    }

    public async Task<MerchantInventoryFoodDto> UpdateFoodInventoryAsync(int actorUserId, int restaurantId, int foodId, UpdateMerchantInventoryRequest request, CancellationToken ct = default)
    {
        var ownedFood = await AssertFoodOwnershipAsync(foodId, restaurantId, ct);

        if (request.StockQuantity.HasValue && request.StockQuantity.Value < 0)
        {
            throw new BusinessRuleException("Số lượng tồn kho phải lớn hơn hoặc bằng 0");
        }

        if (!request.StockQuantity.HasValue && !request.IsAvailable.HasValue)
        {
            throw new BusinessRuleException("Không có dữ liệu cập nhật tồn kho");
        }

        var updated = await _merchantRepository.UpdateFoodInventoryAsync(
            ownedFood.Id,
            request.StockQuantity,
            request.IsAvailable,
            ct);

        await _cache.RemoveAsync(CacheKeys.FoodsAll, ct);
        await _cache.RemoveAsync(CacheKeys.FoodDetail(ownedFood.Id), ct);

        await _auditLogRepository.LogActionAsync(
            actorUserId,
            UserRoles.Merchant,
            "MERCHANT_INVENTORY_UPDATE",
            "Food",
            ownedFood.Id.ToString(),
            new { restaurantId, updated.StockQuantity, updated.IsAvailable },
            ct);

        return new MerchantInventoryFoodDto(
            updated.Id,
            updated.Name,
            updated.StockQuantity,
            updated.IsAvailable,
            updated.UpdatedAt);
    }

    public async Task DeleteFoodAsync(int actorUserId, int restaurantId, int foodId, CancellationToken ct = default)
    {
        var ownedFood = await AssertFoodOwnershipAsync(foodId, restaurantId, ct);
        var actorContext = new ActorContext(actorUserId, UserRoles.Merchant);

        await _foodService.DeleteFoodAsync(
            ownedFood.Id,
            actorContext,
            ct);
        await _cache.RemoveAsync(CacheKeys.FoodDetail(ownedFood.Id), ct);

        await _auditLogRepository.LogActionAsync(
            actorUserId,
            UserRoles.Merchant,
            "MERCHANT_FOOD_DELETE",
            "Food",
            ownedFood.Id.ToString(),
            new { restaurantId, ownedFood.Name },
            ct);
    }

    public async Task<PagedItemsResult<OrderDto>> ListOrdersAsync(int restaurantId, MerchantOrdersQueryRequest query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var limit = Math.Clamp(query.Limit, 1, 100);

        var (items, total) = await _merchantRepository.FindOrdersByRestaurantAsync(
            restaurantId,
            query.Status,
            query.Search,
            page,
            limit,
            ct);

        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)limit));
        var paginationMeta = new PaginationMeta { Page = page, Limit = limit, Total = total, TotalPages = totalPages };
        return new PagedItemsResult<OrderDto>(
            items.Select(o => o.ToDto()).ToList(),
            paginationMeta);
    }

    public async Task<OrderDto> UpdateOrderStatusAsync(int actorUserId, int restaurantId, int orderId, string newStatus, CancellationToken ct = default)
    {
        if (orderId <= 0)
        {
            throw new BusinessRuleException("ID đơn hàng không hợp lệ");
        }

        if (!ValidOrderStatuses.Contains(newStatus))
        {
            throw new BusinessRuleException("Trạng thái đơn hàng không hợp lệ");
        }

        var order = await _merchantRepository.FindOrderByIdAsync(orderId, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy đơn hàng");

        if (order.RestaurantId != restaurantId)
        {
            throw new ForbiddenAccessException("Bạn không có quyền xử lý đơn hàng của nhà hàng khác");
        }

        if (order.Status == OrderStatuses.Delivered || order.Status == OrderStatuses.Cancelled)
        {
            throw new BusinessRuleException($"Đơn hàng đã ở trạng thái \"{order.Status}\", không thể thay đổi thêm");
        }

        var restoreStock = newStatus == OrderStatuses.Cancelled;
        var updated = await _merchantRepository.UpdateOrderStatusTxAsync(orderId, newStatus, restoreStock, ct)
            ?? throw new BusinessRuleException($"Đơn hàng đã ở trạng thái \"{OrderStatuses.Cancelled}\" hoặc đã thay đổi, không thể cập nhật");

        await _auditLogRepository.LogActionAsync(
            actorUserId,
            UserRoles.Merchant,
            "MERCHANT_ORDER_STATUS_UPDATE",
            "Order",
            orderId.ToString(),
            new { restaurantId, previousStatus = order.Status, newStatus },
            ct);

        return updated.ToDto();
    }

    public async Task<MerchantAnalyticsDto> GetAnalyticsAsync(int restaurantId, int? year, CancellationToken ct = default)
    {
        var targetYear = year.HasValue && year.Value > 2000 ? year.Value : DateTime.UtcNow.Year;
        return await _merchantRepository.GetRestaurantAnalyticsAsync(restaurantId, targetYear, ct);
    }

    public async Task<PagedItemsResult<MerchantReviewItemDto>> ListReviewsAsync(int restaurantId, MerchantReviewsQueryRequest query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var limit = Math.Clamp(query.Limit, 1, 100);

        var (items, total) = await _merchantRepository.FindReviewsByRestaurantAsync(restaurantId, page, limit, ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)limit));

        var dtos = items.Select(r => new MerchantReviewItemDto(
            r.Id,
            r.Rating,
            r.Comment,
            r.UserId,
            r.FoodId,
            r.CreatedAt,
            r.User is null ? null : new MerchantReviewUserDto(r.User.Id, r.User.Name, r.User.Avatar),
            r.Food is null ? null : new MerchantReviewFoodDto(r.Food.Id, r.Food.Name, r.Food.Image)
        )).ToList();
        var paginationMeta = new PaginationMeta { Page = page, Limit = limit, Total = total, TotalPages = totalPages };

        return new PagedItemsResult<MerchantReviewItemDto>(
            dtos,
            paginationMeta);
    }

    private async Task<Food> AssertFoodOwnershipAsync(int foodId, int restaurantId, CancellationToken ct)
    {
        if (foodId <= 0)
        {
            throw new BusinessRuleException("ID món ăn không hợp lệ");
        }

        var food = await _merchantRepository.FindFoodByIdAsync(foodId, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy món ăn");

        if (food.RestaurantId != restaurantId)
        {
            throw new ForbiddenAccessException("Bạn không có quyền thao tác trên món ăn của nhà hàng khác");
        }

        return food;
    }
}
