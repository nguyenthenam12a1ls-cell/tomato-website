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

public sealed class RestaurantService : IRestaurantService
{
    private readonly IRestaurantRepository _restaurantRepository;
    private readonly IGeoClient _geoClient;
    private readonly IFileStorageService _fileStorage;
    private readonly ICacheService _cache;
    private readonly IAuditLogRepository _auditLogRepository;

    public RestaurantService(
        IRestaurantRepository restaurantRepository,
        IGeoClient geoClient,
        IFileStorageService fileStorage,
        ICacheService cache,
        IAuditLogRepository auditLogRepository)
    {
        _restaurantRepository = restaurantRepository;
        _geoClient = geoClient;
        _fileStorage = fileStorage;
        _cache = cache;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<IReadOnlyList<RestaurantDto>> GetPublicApprovedAsync(CancellationToken ct = default)
    {
        var items = await _restaurantRepository.FindPublicApprovedOrderedAsync(ct);
        return items.Select(x => x.ToPublicDto()).ToList();
    }

    public async Task<IReadOnlyList<RestaurantDto>> GetAllForAdminAsync(string? approvalStatus = null, CancellationToken ct = default)
    {
        var items = await _restaurantRepository.FindAllOrderedAsync(approvalStatus, ct);
        return items.Select(x => x.Restaurant.ToDto(new RestaurantCountDto(x.FoodsCount, x.OrdersCount))).ToList();
    }

    public async Task<NearbyRestaurantsResponseDto> GetNearbyRestaurantsAsync(NearbyRestaurantsQuery query, CancellationToken ct = default)
    {
        var hasUserCoords = query.Lat.HasValue && query.Lng.HasValue &&
            !double.IsNaN(query.Lat.Value) && !double.IsNaN(query.Lng.Value);

        double? parsedRadius = null;
        if (!string.Equals(query.Radius, "all", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(query.Radius))
        {
            parsedRadius = double.TryParse(query.Radius, out var r) && r > 0 ? Math.Max(1, r) : 10;
        }
        else if (string.IsNullOrWhiteSpace(query.Radius))
        {
            parsedRadius = 10;
        }

        var rawRestaurants = await _restaurantRepository.FindWithLocationFilterAsync(
            query.Province,
            query.District,
            onlyApproved: true,
            ct);

        var enriched = rawRestaurants.Select(rest =>
        {
            double? distanceKm = null;
            if (hasUserCoords && rest.Latitude.HasValue && rest.Longitude.HasValue)
            {
                distanceKm = _geoClient.CalculateDistanceKm(
                    query.Lat!.Value,
                    query.Lng!.Value,
                    rest.Latitude.Value,
                    rest.Longitude.Value);
            }

            bool? isNearby = distanceKm.HasValue && parsedRadius.HasValue
                ? distanceKm.Value <= parsedRadius.Value
                : distanceKm.HasValue;

            var (eta, fee) = EstimateDeliveryFromDistance(distanceKm);
            return rest.ToDto(
                count: null,
                distanceKm: distanceKm,
                isNearby: isNearby,
                estimatedDeliveryTime: eta,
                estimatedDeliveryFee: fee);
        }).ToList();

        if (hasUserCoords)
        {
            enriched.Sort((a, b) =>
            {
                if (!a.DistanceKm.HasValue && !b.DistanceKm.HasValue) return 0;
                if (!a.DistanceKm.HasValue) return 1;
                if (!b.DistanceKm.HasValue) return -1;
                return a.DistanceKm.Value.CompareTo(b.DistanceKm.Value);
            });
        }

        var nearbyList = hasUserCoords && parsedRadius.HasValue
            ? enriched.Where(r => r.IsNearby == true).ToList()
            : enriched;

        var hasNearby = nearbyList.Count > 0;

        return new NearbyRestaurantsResponseDto(
            Restaurants: hasNearby ? nearbyList : enriched,
            AllRestaurants: enriched,
            NearbyCount: hasUserCoords ? nearbyList.Count : enriched.Count,
            TotalCount: enriched.Count,
            FallbackToAll: hasUserCoords && parsedRadius.HasValue && !hasNearby,
            AppliedRadiusKm: parsedRadius,
            UserLocation: hasUserCoords ? new UserLocationPointDto(query.Lat!.Value, query.Lng!.Value) : null);
    }

    public async Task<RestaurantDto> GetRestaurantByIdAsync(int id, CancellationToken ct = default)
    {
        if (id <= 0)
        {
            throw new BusinessRuleException("ID nhà hàng không hợp lệ");
        }

        var restaurant = await _restaurantRepository.FindByIdAsync(id, ct)
            ?? throw new EntityNotFoundException("Nhà hàng không tồn tại");

        return restaurant.ToDto();
    }

    public async Task<RestaurantDto> ApplyPartnerAsync(
        int userId,
        ApplyPartnerRequest request,
        UploadedFilePayload? imageFile,
        UploadedFilePayload? logoFile,
        CancellationToken ct = default)
    {
        if (userId <= 0)
        {
            throw new UnauthorizedDomainException("Bạn cần đăng nhập để đăng ký mở quán đối tác");
        }

        var name = request.Name.Trim();
        var address = request.Address.Trim();
        var description = request.Description.Trim();
        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(address) || string.IsNullOrEmpty(description))
        {
            throw new BusinessRuleException("Tên nhà hàng, địa chỉ và mô tả là bắt buộc");
        }

        var existing = await _restaurantRepository.FindByOwnerIdAsync(userId, ct);
        if (existing is not null)
        {
            throw new ConflictException(
                $"Tài khoản của bạn đã có hồ sơ nhà hàng \"{existing.Name}\" (Trạng thái: {existing.ApprovalStatus})");
        }

        var coords = await ResolveCoordinatesAsync(
            request.Latitude,
            request.Longitude,
            address,
            request.District,
            request.Province,
            ct);

        var imageName = imageFile is not null
            ? await _fileStorage.SaveFileAsync(imageFile.Content, imageFile.FileName, null, ct)
            : string.Empty;
        var logoName = logoFile is not null
            ? await _fileStorage.SaveFileAsync(logoFile.Content, logoFile.FileName, null, ct)
            : string.Empty;

        var now = DateTime.UtcNow;
        var created = await _restaurantRepository.CreateAsync(new Restaurant
        {
            Name = name,
            Description = description,
            Address = address,
            Province = request.Province?.Trim() ?? string.Empty,
            District = request.District?.Trim() ?? string.Empty,
            Hours = string.IsNullOrWhiteSpace(request.Hours) ? "08:00-22:00" : request.Hours.Trim(),
            BusinessLicense = request.BusinessLicense?.Trim() ?? string.Empty,
            Image = imageName,
            Logo = logoName,
            Tags = JsonArrayHelper.NormalizeTagStorageString(request.Tags),
            OwnerId = userId,
            ApprovalStatus = ApprovalStatuses.Pending,
            IsOpen = false,
            Latitude = coords?.Latitude,
            Longitude = coords?.Longitude,
            CreatedAt = now,
            UpdatedAt = now
        }, ct);

        await _cache.RemoveAsync(CacheKeys.RestaurantsAll, ct);
        await _auditLogRepository.LogActionAsync(
            userId,
            UserRoles.User,
            "PARTNER_APPLICATION_SUBMIT",
            "Restaurant",
            created.Id.ToString(),
            new { created.Name, created.Province },
            ct);

        return created.ToDto();
    }

    public async Task<RestaurantDto?> GetMyPartnerApplicationAsync(int userId, CancellationToken ct = default)
    {
        var restaurant = await _restaurantRepository.FindByOwnerIdAsync(userId, ct);
        return restaurant?.ToDto();
    }

    public async Task<RestaurantDto> CreateRestaurantAsync(
        CreateRestaurantRequest request,
        UploadedFilePayload? imageFile,
        UploadedFilePayload? logoFile,
        ActorContext actor,
        CancellationToken ct = default)
    {
        var coords = await ResolveCoordinatesAsync(
            request.Latitude,
            request.Longitude,
            request.Address,
            request.District,
            request.Province,
            ct);

        var imageName = imageFile is not null
            ? await _fileStorage.SaveFileAsync(imageFile.Content, imageFile.FileName, null, ct)
            : string.Empty;
        var logoName = logoFile is not null
            ? await _fileStorage.SaveFileAsync(logoFile.Content, logoFile.FileName, null, ct)
            : string.Empty;

        var now = DateTime.UtcNow;
        var created = await _restaurantRepository.CreateAsync(new Restaurant
        {
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            Address = request.Address.Trim(),
            Province = request.Province?.Trim() ?? string.Empty,
            District = request.District?.Trim() ?? string.Empty,
            DeliveryTime = string.IsNullOrWhiteSpace(request.DeliveryTime) ? "30-45'" : request.DeliveryTime.Trim(),
            DeliveryFee = string.IsNullOrWhiteSpace(request.DeliveryFee) ? "15k ship" : request.DeliveryFee.Trim(),
            Hours = string.IsNullOrWhiteSpace(request.Hours) ? "08:00-22:00" : request.Hours.Trim(),
            CategoryMapping = request.CategoryMapping?.Trim() ?? string.Empty,
            Image = imageName,
            Logo = logoName,
            Tags = JsonArrayHelper.NormalizeTagStorageString(request.Tags),
            Rating = request.Rating ?? 0,
            CommissionRate = request.CommissionRate ?? 15.0,
            ApprovalStatus = string.IsNullOrWhiteSpace(request.ApprovalStatus)
                ? ApprovalStatuses.Approved
                : request.ApprovalStatus.Trim(),
            IsOpen = request.IsOpen ?? true,
            OwnerId = request.OwnerId,
            Latitude = coords?.Latitude,
            Longitude = coords?.Longitude,
            CreatedAt = now,
            UpdatedAt = now
        }, ct);

        await _cache.RemoveAsync(CacheKeys.RestaurantsAll, ct);
        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "RESTAURANT_CREATE",
            "Restaurant",
            created.Id.ToString(),
            new { created.Name },
            ct);

        return created.ToDto();
    }

    public async Task<RestaurantDto> UpdateRestaurantAsync(
        UpdateRestaurantRequest request,
        UploadedFilePayload? imageFile,
        UploadedFilePayload? logoFile,
        ActorContext actor,
        CancellationToken ct = default)
    {
        if (!request.Id.HasValue || request.Id.Value <= 0)
        {
            throw new BusinessRuleException("Thiếu ID nhà hàng");
        }

        var existing = await _restaurantRepository.FindByIdAsync(request.Id.Value, ct)
            ?? throw new EntityNotFoundException("Nhà hàng không tồn tại");

        if (imageFile is not null)
        {
            var saved = await _fileStorage.SaveFileAsync(imageFile.Content, imageFile.FileName, null, ct);
            if (!string.IsNullOrWhiteSpace(existing.Image) && !existing.Image.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                _fileStorage.DeleteFile(existing.Image);
            }
            existing.Image = saved;
        }

        if (logoFile is not null)
        {
            var saved = await _fileStorage.SaveFileAsync(logoFile.Content, logoFile.FileName, null, ct);
            if (!string.IsNullOrWhiteSpace(existing.Logo) && !existing.Logo.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                _fileStorage.DeleteFile(existing.Logo);
            }
            existing.Logo = saved;
        }

        if (request.Name is not null) existing.Name = request.Name.Trim();
        if (request.Description is not null) existing.Description = request.Description.Trim();
        if (request.Address is not null) existing.Address = request.Address.Trim();
        if (request.Province is not null) existing.Province = request.Province.Trim();
        if (request.District is not null) existing.District = request.District.Trim();
        if (request.DeliveryTime is not null) existing.DeliveryTime = request.DeliveryTime.Trim();
        if (request.DeliveryFee is not null) existing.DeliveryFee = request.DeliveryFee.Trim();
        if (request.Hours is not null) existing.Hours = request.Hours.Trim();
        if (request.CategoryMapping is not null) existing.CategoryMapping = request.CategoryMapping.Trim();
        if (request.ApprovalStatus is not null) existing.ApprovalStatus = request.ApprovalStatus.Trim();
        if (request.Tags is not null) existing.Tags = JsonArrayHelper.NormalizeTagStorageString(request.Tags);
        if (request.Rating.HasValue) existing.Rating = request.Rating.Value;
        if (request.CommissionRate.HasValue) existing.CommissionRate = request.CommissionRate.Value;
        if (request.Latitude.HasValue) existing.Latitude = request.Latitude.Value;
        if (request.Longitude.HasValue) existing.Longitude = request.Longitude.Value;
        if (request.IsOpen.HasValue) existing.IsOpen = request.IsOpen.Value;

        if (request.OwnerId is not null)
        {
            existing.OwnerId = int.TryParse(request.OwnerId, out var ownerId) && ownerId > 0
                ? ownerId
                : null;
        }

        existing.UpdatedAt = DateTime.UtcNow;

        var updated = await _restaurantRepository.UpdateAsync(existing, ct);
        await _cache.RemoveAsync(CacheKeys.RestaurantsAll, ct);
        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "RESTAURANT_UPDATE",
            "Restaurant",
            updated.Id.ToString(),
            new { updated.Name, updated.IsOpen },
            ct);

        return updated.ToDto();
    }

    public async Task DeleteRestaurantAsync(int id, ActorContext actor, CancellationToken ct = default)
    {
        if (id <= 0)
        {
            throw new BusinessRuleException("Thiếu ID nhà hàng");
        }

        var existing = await _restaurantRepository.FindByIdAsync(id, ct)
            ?? throw new EntityNotFoundException("Nhà hàng không tồn tại");

        await _restaurantRepository.DeleteAsync(existing, ct);
        await _cache.RemoveAsync(CacheKeys.RestaurantsAll, ct);
        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "RESTAURANT_DELETE",
            "Restaurant",
            id.ToString(),
            new { existing.Name },
            ct);
    }

    private async Task<(double Latitude, double Longitude)?> ResolveCoordinatesAsync(
        double? lat,
        double? lng,
        string? address,
        string? district,
        string? province,
        CancellationToken ct)
    {
        if (lat.HasValue && lng.HasValue && !double.IsNaN(lat.Value) && !double.IsNaN(lng.Value))
        {
            return (lat.Value, lng.Value);
        }

        var parts = new[] { address, district, province }
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!.Trim());
        var query = string.Join(", ", parts);
        if (string.IsNullOrWhiteSpace(query))
        {
            return null;
        }

        return await _geoClient.GeocodeAddressAsync(query, ct);
    }

    private static (string? Eta, string? Fee) EstimateDeliveryFromDistance(double? distanceKm)
    {
        if (!distanceKm.HasValue) return (null, null);
        var mins = (int)Math.Min(60, Math.Max(15, Math.Round(15 + distanceKm.Value * 3)));
        var feeK = (int)Math.Max(10, Math.Round(10 + distanceKm.Value * 3));
        return ($"{mins}-{mins + 10}'", $"{feeK}k ship");
    }
}
