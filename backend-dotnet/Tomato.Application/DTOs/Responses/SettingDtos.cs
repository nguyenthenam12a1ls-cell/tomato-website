using System.Text.Json.Serialization;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.Interfaces.ExternalServices;

namespace Tomato.Application.DTOs.Responses;

public sealed record RuntimeSettingPublicDto(
    [property: JsonPropertyName("deliveryFeeUSD")] double DeliveryFeeUsd,
    double VatRate,
    bool MaintenanceMode,
    string SupportHotline,
    string PlatformName);

public sealed record SystemSettingItemDto(
    int? Id,
    string Key,
    string Value,
    string Description,
    DateTime? UpdatedAt = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    bool? IsDefault = null);
