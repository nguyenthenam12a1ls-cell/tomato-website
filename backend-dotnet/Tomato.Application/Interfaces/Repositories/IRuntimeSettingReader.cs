using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public sealed record OrderRuntimeSettings(double DeliveryFeeUsd, double VatRate, bool MaintenanceMode);

public interface IRuntimeSettingReader
{
    Task<OrderRuntimeSettings> GetOrderRuntimeSettingsAsync(CancellationToken ct = default);
}
