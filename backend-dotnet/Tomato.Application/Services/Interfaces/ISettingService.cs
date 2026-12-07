using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface ISettingService
{
    Task<RuntimeSettingPublicDto> GetRuntimeConfigAsync(CancellationToken ct = default);
    Task<IReadOnlyList<SystemSettingItemDto>> GetAllSettingsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<SystemSettingItemDto>> UpdateSettingsAsync(IReadOnlyList<SettingEntryUpdate> entries, ActorContext actor, CancellationToken ct = default);
}
