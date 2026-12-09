using System.Globalization;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Exceptions;

namespace Tomato.Application.Services.Implementations;

public sealed class SettingService : ISettingService
{
    private static readonly Dictionary<string, (string Value, string Description)> DefaultSettings = new(StringComparer.Ordinal)
    {
        ["default_shipping_fee"] = ("2", "Phí giao hàng tiêu chuẩn (USD)"),
        ["vat_rate"] = ("0.08", "Thuế VAT (tỷ lệ thập phân, VD: 0.08 = 8%)"),
        ["maintenance_mode"] = ("false", "Bật/tắt chế độ bảo trì hệ thống"),
        ["support_hotline"] = ("1900 866 286", "Hotline hỗ trợ khách hàng"),
        ["platform_name"] = ("Tomato Food Delivery", "Tên hiển thị nền tảng")
    };

    private readonly ISettingRepository _settingRepository;
    private readonly IAuditLogRepository _auditLogRepository;

    public SettingService(ISettingRepository settingRepository, IAuditLogRepository auditLogRepository)
    {
        _settingRepository = settingRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<RuntimeSettingPublicDto> GetRuntimeConfigAsync(CancellationToken ct = default)
    {
        var rows = await _settingRepository.FindAllAsync(ct);
        var map = rows.ToDictionary(r => r.Key, r => r.Value);

        var feeRaw = map.GetValueOrDefault("default_shipping_fee", DefaultSettings["default_shipping_fee"].Value);
        var vatRaw = map.GetValueOrDefault("vat_rate", DefaultSettings["vat_rate"].Value);

        var fee = double.TryParse(feeRaw, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedFee) && parsedFee >= 0 ? parsedFee : 2.0;
        var vat = double.TryParse(vatRaw, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedVat) && parsedVat is >= 0 and <= 1 ? parsedVat : 0.08;
        var maint = string.Equals(map.GetValueOrDefault("maintenance_mode", "false"), "true", StringComparison.OrdinalIgnoreCase);

        return new RuntimeSettingPublicDto(
            fee,
            vat,
            maint,
            map.GetValueOrDefault("support_hotline", DefaultSettings["support_hotline"].Value),
            map.GetValueOrDefault("platform_name", DefaultSettings["platform_name"].Value));
    }

    public async Task<IReadOnlyList<SystemSettingItemDto>> GetAllSettingsAsync(CancellationToken ct = default)
    {
        var rows = await _settingRepository.FindAllAsync(ct);
        var existingMap = rows.ToDictionary(r => r.Key);
        var merged = new List<SystemSettingItemDto>();

        foreach (var (key, def) in DefaultSettings)
        {
            if (existingMap.TryGetValue(key, out var row))
            {
                var systemSettingItemDto = new SystemSettingItemDto(row.Id, row.Key, row.Value, row.Description, row.UpdatedAt);
                merged.Add(systemSettingItemDto);
            }
            else
            {
                var systemSettingItemDto = new SystemSettingItemDto(null, key, def.Value, def.Description, null, IsDefault: true);
                merged.Add(systemSettingItemDto);
            }
        }

        foreach (var row in rows)
        {
            if (!DefaultSettings.ContainsKey(row.Key))
            {
                var systemSettingItemDto = new SystemSettingItemDto(row.Id, row.Key, row.Value, row.Description, row.UpdatedAt);
                merged.Add(systemSettingItemDto);
            }
        }

        return merged;
    }

    public async Task<IReadOnlyList<SystemSettingItemDto>> UpdateSettingsAsync(IReadOnlyList<SettingEntryUpdate> entries, ActorContext actor, CancellationToken ct = default)
    {
        var validEntries = entries.Where(e => !string.IsNullOrWhiteSpace(e.Key)).ToList();
        if (validEntries.Count == 0)
        {
            throw new BusinessRuleException("Không có cấu hình nào để cập nhật");
        }

        var savedList = new List<(string Key, string Value)>();

        foreach (var entry in validEntries)
        {
            var key = entry.Key.Trim();
            if (key == "default_shipping_fee" &&
                (!double.TryParse(entry.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var fee) || fee < 0))
            {
                throw new BusinessRuleException("Phí giao hàng không hợp lệ");
            }

            if (key == "vat_rate" &&
                (!double.TryParse(entry.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var vat) || vat is < 0 or > 1))
            {
                throw new BusinessRuleException("VAT phải nằm trong khoảng 0 đến 1 (VD: 0.08)");
            }

            var desc = entry.Description ?? (DefaultSettings.TryGetValue(key, out var def) ? def.Description : string.Empty);
            var saved = await _settingRepository.UpsertSettingAsync(key, entry.Value, desc, ct);
            savedList.Add((saved.Key, saved.Value));
        }

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "SYSTEM_SETTING_UPDATE",
            "SystemSetting",
            string.Join(",", savedList.Select(s => s.Key)),
            savedList.Select(s => new { key = s.Key, value = s.Value }),
            ct);

        return await GetAllSettingsAsync(ct);
    }
}
