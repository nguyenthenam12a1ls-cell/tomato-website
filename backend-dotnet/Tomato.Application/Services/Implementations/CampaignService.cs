using System.Text.RegularExpressions;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Mappings;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;

namespace Tomato.Application.Services.Implementations;

public sealed partial class CampaignService : ICampaignService
{
    private static readonly HashSet<string> ValidStatuses = new(StringComparer.Ordinal) { "draft", "active", "ended" };

    private readonly ICampaignRepository _campaignRepository;
    private readonly IBannerRepository _bannerRepository;
    private readonly IAuditLogRepository _auditLogRepository;

    public CampaignService(ICampaignRepository campaignRepository, IBannerRepository bannerRepository, IAuditLogRepository auditLogRepository)
    {
        _campaignRepository = campaignRepository;
        _bannerRepository = bannerRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<IReadOnlyList<CampaignDto>> ListActiveCampaignsAsync(CancellationToken ct = default)
    {
        var items = await _campaignRepository.FindAllOrderedAsync(ct);
        var now = DateTime.UtcNow;
        return items
            .Where(c =>
                c.Status == "active" &&
                (!c.StartsAt.HasValue || c.StartsAt.Value <= now) &&
                (!c.EndsAt.HasValue || c.EndsAt.Value > now))
            .Select(c => c.ToDto())
            .ToList();
    }

    public async Task<IReadOnlyList<CampaignDto>> ListAllCampaignsAsync(CancellationToken ct = default)
    {
        var items = await _campaignRepository.FindAllOrderedAsync(ct);
        return items.Select(c => c.ToDto()).ToList();
    }

    public async Task<CampaignDto> CreateCampaignAsync(UpsertCampaignRequest request, ActorContext actor, CancellationToken ct = default)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        var slug = ToSlug(string.IsNullOrWhiteSpace(request.Slug) ? name : request.Slug);
        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(slug))
        {
            throw new BusinessRuleException("Tên chiến dịch và slug là bắt buộc");
        }

        if (await _campaignRepository.FindBySlugAsync(slug, ct) is not null)
        {
            throw new ConflictException("Slug chiến dịch đã tồn tại");
        }

        if (request.BannerId.HasValue)
        {
            if (request.BannerId.Value <= 0 || await _bannerRepository.FindByIdAsync(request.BannerId.Value, ct) is null)
            {
                throw new EntityNotFoundException("Không tìm thấy banner liên kết");
            }
        }

        var status = request.Status is not null && ValidStatuses.Contains(request.Status) ? request.Status : "draft";
        var now = DateTime.UtcNow;
        var campaign = new Campaign
        {
            Name = name,
            Slug = slug,
            Description = request.Description?.Trim() ?? string.Empty,
            Status = status,
            StartsAt = request.StartsAt.ToUtc(),
            EndsAt = request.EndsAt.ToUtc(),
            BannerId = request.BannerId,
            CreatedAt = now,
            UpdatedAt = now
        };

        var created = await _campaignRepository.CreateAsync(campaign, ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "CAMPAIGN_CREATE",
            "Campaign",
            created.Id.ToString(),
            new { created.Name, created.Status },
            ct);

        return created.ToDto();
    }

    public async Task<CampaignDto> UpdateCampaignAsync(int id, UpsertCampaignRequest request, ActorContext actor, CancellationToken ct = default)
    {
        if (id <= 0)
        {
            throw new BusinessRuleException("ID chiến dịch không hợp lệ");
        }
        var existing = await _campaignRepository.FindByIdAsync(id, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch");

        if (request.Name is not null)
        {
            existing.Name = request.Name.Trim();
        }
        if (request.Slug is not null)
        {
            existing.Slug = ToSlug(request.Slug);
        }
        if (request.Description is not null)
        {
            existing.Description = request.Description.Trim();
        }
        if (request.Status is not null && ValidStatuses.Contains(request.Status))
        {
            existing.Status = request.Status;
        }
        if (request.StartsAt.HasValue)
        {
            existing.StartsAt = request.StartsAt.ToUtc();
        }
        if (request.EndsAt.HasValue)
        {
            existing.EndsAt = request.EndsAt.ToUtc();
        }
        if (request.BannerId.HasValue)
        {
            if (request.BannerId.Value <= 0 || await _bannerRepository.FindByIdAsync(request.BannerId.Value, ct) is null)
            {
                throw new EntityNotFoundException("Không tìm thấy banner liên kết");
            }
            existing.BannerId = request.BannerId;
        }
        existing.UpdatedAt = DateTime.UtcNow;

        var updated = await _campaignRepository.UpdateAsync(existing, ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "CAMPAIGN_UPDATE",
            "Campaign",
            id.ToString(),
            new { updated.Name, updated.Status },
            ct);

        return updated.ToDto();
    }

    public async Task DeleteCampaignAsync(int id, ActorContext actor, CancellationToken ct = default)
    {
        if (id <= 0)
        {
            throw new BusinessRuleException("ID chiến dịch không hợp lệ");
        }
        var existing = await _campaignRepository.FindByIdAsync(id, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy chiến dịch");

        await _campaignRepository.DeleteAsync(existing, ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "CAMPAIGN_DELETE",
            "Campaign",
            id.ToString(),
            new { existing.Name },
            ct);
    }

    private static string ToSlug(string? text)
    {
        return SlugRegex().Replace((text ?? string.Empty).Trim().ToLowerInvariant(), "-").Trim('-');
    }

    [GeneratedRegex("[^a-z0-9-]+")]
    private static partial Regex SlugRegex();
}
