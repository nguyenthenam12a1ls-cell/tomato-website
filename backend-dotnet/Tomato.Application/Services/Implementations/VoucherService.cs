using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Mappings;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;

namespace Tomato.Application.Services.Implementations;

public sealed class VoucherService : IVoucherService
{
    private readonly IVoucherRepository _voucherRepository;
    private readonly IAuditLogRepository _auditLogRepository;

    public VoucherService(IVoucherRepository voucherRepository, IAuditLogRepository auditLogRepository)
    {
        _voucherRepository = voucherRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<VoucherDto> CreateVoucherAsync(CreateVoucherRequest request, ActorContext actor, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Code) || !request.Discount.HasValue || !request.ExpiresAt.HasValue)
        {
            throw new BusinessRuleException("Vui lòng điền đầy đủ thông tin voucher");
        }

        var expiresAtUtc = request.ExpiresAt.Value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(request.ExpiresAt.Value, DateTimeKind.Utc)
            : request.ExpiresAt.Value.ToUniversalTime();
        var voucher = new Voucher
        {
            Code = request.Code.Trim().ToUpperInvariant(),
            Discount = request.Discount.Value,
            DiscountType = string.IsNullOrWhiteSpace(request.DiscountType) ? "percent" : request.DiscountType.Trim(),
            MinOrder = request.MinOrder ?? 0,
            MaxUses = request.MaxUses ?? 100,
            ExpiresAt = expiresAtUtc,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var created = await _voucherRepository.CreateAsync(voucher, ct);

        if (actor.UserId.HasValue)
        {
            await _auditLogRepository.LogActionAsync(
                actor.UserId,
                actor.Role,
                "VOUCHER_CREATE",
                "Voucher",
                created.Id.ToString(),
                new { created.Code, created.Discount },
                ct);
        }

        return created.ToDto();
    }

    public async Task<ApplyVoucherResponseDto> ApplyVoucherAsync(string code, double orderAmount, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new BusinessRuleException("Vui lòng nhập mã giảm giá");
        }

        var voucher = await _voucherRepository.FindByCodeAsync(code.Trim().ToUpperInvariant(), ct)
            ?? throw new EntityNotFoundException("Mã giảm giá không tồn tại");

        if (!voucher.IsActive)
        {
            throw new BusinessRuleException("Mã giảm giá đã bị vô hiệu hóa");
        }
        if (DateTime.UtcNow > voucher.ExpiresAt)
        {
            throw new BusinessRuleException("Mã giảm giá đã hết hạn");
        }
        if (voucher.UsedCount >= voucher.MaxUses)
        {
            throw new BusinessRuleException("Mã giảm giá đã hết lượt sử dụng");
        }
        if (orderAmount < voucher.MinOrder)
        {
            throw new BusinessRuleException($"Đơn hàng cần đạt tối thiểu $ {voucher.MinOrder}");
        }

        var isPercent = string.Equals(voucher.DiscountType, "percent", StringComparison.OrdinalIgnoreCase);
        var rawDiscount = isPercent
            ? (orderAmount * voucher.Discount) / 100.0
            : voucher.Discount;
        var discountAmount = Math.Round(Math.Min(Math.Max(0, orderAmount), Math.Max(0, rawDiscount)), 2, MidpointRounding.AwayFromZero);

        var msg = isPercent
            ? $"Áp dụng thành công! Giảm {voucher.Discount}%"
            : $"Áp dụng thành công! Giảm ${voucher.Discount}";

        return new ApplyVoucherResponseDto(
            voucher.Code,
            isPercent ? voucher.Discount : 0,
            discountAmount,
            msg);
    }

    public async Task<IReadOnlyList<VoucherDto>> ListActiveVouchersAsync(CancellationToken ct = default)
    {
        var items = await _voucherRepository.FindActiveAsync(ct);
        return items.Select(v => v.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<VoucherDto>> ListAllForAdminAsync(CancellationToken ct = default)
    {
        var items = await _voucherRepository.FindAllAdminAsync(ct);
        return items.Select(v => v.ToDto()).ToList();
    }

    public async Task<VoucherDto> UpdateVoucherAsync(int id, UpdateVoucherRequest request, ActorContext actor, CancellationToken ct = default)
    {
        if (id <= 0)
        {
            throw new BusinessRuleException("ID voucher không hợp lệ");
        }
        var existing = await _voucherRepository.FindByIdAsync(id, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy voucher");

        if (request.Code is not null)
        {
            existing.Code = request.Code.Trim().ToUpperInvariant();
        }
        if (request.Discount.HasValue)
        {
            existing.Discount = request.Discount.Value;
        }
        if (request.DiscountType is not null)
        {
            existing.DiscountType = request.DiscountType.Trim();
        }
        if (request.MinOrder.HasValue)
        {
            existing.MinOrder = request.MinOrder.Value;
        }
        if (request.MaxUses.HasValue)
        {
            existing.MaxUses = request.MaxUses.Value;
        }
        if (request.IsActive.HasValue)
        {
            existing.IsActive = request.IsActive.Value;
        }
        if (request.ExpiresAt.HasValue)
        {
            existing.ExpiresAt = request.ExpiresAt.Value.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(request.ExpiresAt.Value, DateTimeKind.Utc)
                : request.ExpiresAt.Value.ToUniversalTime();
        }

        var updated = await _voucherRepository.UpdateAsync(existing, ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "VOUCHER_UPDATE",
            "Voucher",
            id.ToString(),
            new { updated.Code, updated.Discount, updated.IsActive },
            ct);

        return updated.ToDto();
    }

    public async Task<VoucherDto> ToggleVoucherStatusAsync(int id, ActorContext actor, CancellationToken ct = default)
    {
        if (id <= 0)
        {
            throw new BusinessRuleException("ID voucher không hợp lệ");
        }
        var existing = await _voucherRepository.FindByIdAsync(id, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy voucher");

        existing.IsActive = !existing.IsActive;
        var updated = await _voucherRepository.UpdateAsync(existing, ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "VOUCHER_TOGGLE",
            "Voucher",
            id.ToString(),
            new { updated.Code, updated.IsActive },
            ct);

        return updated.ToDto();
    }

    public async Task DeleteVoucherAsync(int id, ActorContext actor, CancellationToken ct = default)
    {
        if (id <= 0)
        {
            throw new BusinessRuleException("ID voucher không hợp lệ");
        }
        var existing = await _voucherRepository.FindByIdAsync(id, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy voucher");

        await _voucherRepository.DeleteAsync(existing, ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "VOUCHER_DELETE",
            "Voucher",
            id.ToString(),
            new { existing.Code },
            ct);
    }
}
