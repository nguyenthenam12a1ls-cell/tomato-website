using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.ExternalServices;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Mappings;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;

namespace Tomato.Application.Services.Implementations;

public sealed class BannerService : IBannerService
{
    private readonly IBannerRepository _bannerRepository;
    private readonly IFileStorageService _fileStorage;
    private readonly IAuditLogRepository _auditLogRepository;

    public BannerService(IBannerRepository bannerRepository, IFileStorageService fileStorage, IAuditLogRepository auditLogRepository)
    {
        _bannerRepository = bannerRepository;
        _fileStorage = fileStorage;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<IReadOnlyList<BannerDto>> ListPublicBannersAsync(string? position, CancellationToken ct = default)
    {
        var items = await _bannerRepository.FindActiveOrderedAsync(ct);
        var now = DateTime.UtcNow;

        return items
            .Where(b =>
                (string.IsNullOrWhiteSpace(position) || b.Position == position) &&
                string.Equals(b.Status, "published", StringComparison.Ordinal) &&
                (!b.PublishedAt.HasValue || b.PublishedAt.Value <= now) &&
                (!b.ExpiresAt.HasValue || b.ExpiresAt.Value > now))
            .Select(b => b.ToDto())
            .ToList();
    }

    public async Task<IReadOnlyList<BannerDto>> ListAllBannersAsync(CancellationToken ct = default)
    {
        var items = await _bannerRepository.FindAllOrderedAsync(ct);
        return items.Select(b => b.ToDto()).ToList();
    }

    public async Task<BannerDto> CreateBannerAsync(CreateBannerRequest request, UploadedFilePayload? imageFile, ActorContext actor, CancellationToken ct = default)
    {
        var title = request.Title.Trim();
        if (string.IsNullOrEmpty(title))
        {
            throw new BusinessRuleException("Tiêu đề banner là bắt buộc");
        }

        if (imageFile is null && string.IsNullOrWhiteSpace(request.Image))
        {
            throw new BusinessRuleException("Ảnh banner là bắt buộc");
        }

        var imageName = imageFile is not null
            ? await _fileStorage.SaveFileAsync(imageFile.Content, imageFile.FileName, null, ct)
            : request.Image!.Trim();

        var now = DateTime.UtcNow;
        var banner = new Banner
        {
            Title = title,
            Subtitle = request.Subtitle?.Trim() ?? string.Empty,
            CtaText = request.CtaText?.Trim() ?? string.Empty,
            Image = imageName,
            Link = request.Link?.Trim() ?? string.Empty,
            Position = string.IsNullOrWhiteSpace(request.Position) ? "home_top" : request.Position.Trim(),
            Status = request.Status == "draft" ? "draft" : "published",
            PublishedAt = request.PublishedAt.ToUtc(),
            ExpiresAt = request.ExpiresAt.ToUtc(),
            IsActive = request.IsActive ?? true,
            OrderIndex = request.OrderIndex ?? 0,
            CreatedAt = now,
            UpdatedAt = now
        };
        var created = await _bannerRepository.CreateAsync(banner, ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "BANNER_CREATE",
            "Banner",
            created.Id.ToString(),
            new { created.Title, created.Position, created.Status },
            ct);

        return created.ToDto();
    }

    public async Task<BannerDto> UpdateBannerAsync(int id, UpdateBannerRequest request, UploadedFilePayload? imageFile, ActorContext actor, CancellationToken ct = default)
    {
        if (id <= 0)
        {
            throw new BusinessRuleException("ID banner không hợp lệ");
        }
        var existing = await _bannerRepository.FindByIdAsync(id, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy banner");

        if (request.Title is not null)
        {
            var trimmed = request.Title.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                throw new BusinessRuleException("Tiêu đề banner không được rỗng");
            }
            existing.Title = trimmed;
        }

        if (imageFile is not null)
        {
            var saved = await _fileStorage.SaveFileAsync(imageFile.Content, imageFile.FileName, null, ct);
            if (!string.IsNullOrWhiteSpace(existing.Image) && !existing.Image.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                _fileStorage.DeleteFile(existing.Image);
            }
            existing.Image = saved;
        }

        if (request.Subtitle is not null)
        {
            existing.Subtitle = request.Subtitle.Trim();
        }
        if (request.CtaText is not null)
        {
            existing.CtaText = request.CtaText.Trim();
        }
        if (request.Link is not null)
        {
            existing.Link = request.Link.Trim();
        }
        if (request.Position is not null)
        {
            existing.Position = request.Position.Trim();
        }
        if (request.Status is not null)
        {
            existing.Status = request.Status == "draft" ? "draft" : "published";
        }
        if (request.PublishedAt.HasValue)
        {
            existing.PublishedAt = request.PublishedAt.ToUtc();
        }
        if (request.ExpiresAt.HasValue)
        {
            existing.ExpiresAt = request.ExpiresAt.ToUtc();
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

        var updated = await _bannerRepository.UpdateAsync(existing, ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "BANNER_UPDATE",
            "Banner",
            id.ToString(),
            new { updated.Title, updated.Status, updated.IsActive },
            ct);

        return updated.ToDto();
    }

    public async Task DeleteBannerAsync(int id, ActorContext actor, CancellationToken ct = default)
    {
        if (id <= 0)
        {
            throw new BusinessRuleException("ID banner không hợp lệ");
        }
        var existing = await _bannerRepository.FindByIdAsync(id, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy banner");

        _fileStorage.DeleteFile(existing.Image);
        await _bannerRepository.DeleteAsync(existing, ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "BANNER_DELETE",
            "Banner",
            id.ToString(),
            new { existing.Title },
            ct);
    }
}
