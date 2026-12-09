using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed class RuntimeSettingReader : IRuntimeSettingReader
{
    private readonly TomatoDbContext _db;

    public RuntimeSettingReader(TomatoDbContext db)
    {
        _db = db;
    }

    public async Task<OrderRuntimeSettings> GetOrderRuntimeSettingsAsync(CancellationToken ct = default)
    {
        try
        {
            var rows = await _db.SystemSettings.AsNoTracking().ToListAsync(ct);
            var map = rows.ToDictionary(r => r.Key, r => r.Value);

            var deliveryFee = map.TryGetValue("default_shipping_fee", out var feeRaw) &&
                              double.TryParse(feeRaw, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedFee) &&
                              parsedFee >= 0
                ? parsedFee
                : 2.0;

            var vatRate = map.TryGetValue("vat_rate", out var vatRaw) &&
                          double.TryParse(vatRaw, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedVat) &&
                          parsedVat is >= 0 and <= 1
                ? parsedVat
                : 0.08;

            var maintenanceMode = map.TryGetValue("maintenance_mode", out var maintRaw) &&
                                  string.Equals(maintRaw, "true", StringComparison.OrdinalIgnoreCase);

            return new OrderRuntimeSettings(deliveryFee, vatRate, maintenanceMode);
        }
        catch
        {
            return new OrderRuntimeSettings(2.0, 0.08, false);
        }
    }
}
