using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Tomato.Api.Authorization;
using Tomato.Api.Extensions;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Services.Interfaces;

namespace Tomato.Api.Controllers;

[ApiController]
[Route("api/settings")]
[EnableRateLimiting("generalLimiter")]
public sealed class SettingController : ControllerBase
{
    private readonly ISettingService _settingService;

    public SettingController(ISettingService settingService)
    {
        _settingService = settingService;
    }

    [HttpGet("public")]
    public async Task<IActionResult> GetPublicSettings(CancellationToken ct)
    {
        var config = await _settingService.GetRuntimeConfigAsync(ct);
        return Ok(ApiResponse<RuntimeSettingPublicDto>.Ok("Lấy cấu hình hệ thống thành công", config));
    }

    [HttpGet]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> GetAdminSettings(CancellationToken ct)
    {
        var settings = await _settingService.GetAllSettingsAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<SystemSettingItemDto>>.Ok("Lấy toàn bộ cài đặt hệ thống thành công", settings));
    }

    [HttpPut]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public async Task<IActionResult> UpdateSettings([FromBody] JsonElement body, CancellationToken ct)
    {
        var entries = ParseEntries(body);
        var updated = await _settingService.UpdateSettingsAsync(entries, this.GetActorContext(), ct);
        return Ok(ApiResponse<IReadOnlyList<SystemSettingItemDto>>.Ok("Cập nhật cấu hình hệ thống thành công", updated));
    }

    private static List<SettingEntryUpdate> ParseEntries(JsonElement body)
    {
        var source = body.ValueKind == JsonValueKind.Object && body.TryGetProperty("settings", out var nested)
            ? nested
            : body;

        var list = new List<SettingEntryUpdate>();

        if (source.ValueKind == JsonValueKind.Array)
        {
            foreach (var el in source.EnumerateArray())
            {
                var key = el.TryGetProperty("key", out var kEl) ? kEl.GetString() ?? string.Empty : string.Empty;
                var val = el.TryGetProperty("value", out var vEl) ? JsonElementToString(vEl) : string.Empty;
                var desc = el.TryGetProperty("description", out var dEl) ? dEl.GetString() : null;
                var settingEntryUpdate = new SettingEntryUpdate(key, val, desc);
                list.Add(settingEntryUpdate);
            }
            return list;
        }

        if (source.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in source.EnumerateObject())
            {
                if (prop.Value.ValueKind == JsonValueKind.Object)
                {
                    var val = prop.Value.TryGetProperty("value", out var vEl) ? JsonElementToString(vEl) : string.Empty;
                    var desc = prop.Value.TryGetProperty("description", out var dEl) ? dEl.GetString() : null;
                    var settingEntryUpdate = new SettingEntryUpdate(prop.Name, val, desc);
                    list.Add(settingEntryUpdate);
                }
                else
                {
                    var settingEntryUpdate = new SettingEntryUpdate(prop.Name, JsonElementToString(prop.Value));
                    list.Add(settingEntryUpdate);
                }
            }
        }

        return list;
    }

    private static string JsonElementToString(JsonElement el)
    {
        return el.ValueKind switch
    {
        JsonValueKind.String => el.GetString() ?? string.Empty,
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        JsonValueKind.Null or JsonValueKind.Undefined => string.Empty,
        _ => el.GetRawText()
    };
    }
}
