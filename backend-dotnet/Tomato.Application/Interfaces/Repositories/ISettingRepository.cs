using Tomato.Application.DTOs.Responses;
using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public interface ISettingRepository
{
    Task<IReadOnlyList<SystemSetting>> FindAllAsync(CancellationToken ct = default);
    Task<SystemSetting> UpsertSettingAsync(string key, string value, string description, CancellationToken ct = default);
}
