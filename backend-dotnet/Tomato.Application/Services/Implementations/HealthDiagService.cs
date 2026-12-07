using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Services.Interfaces;

namespace Tomato.Application.Services.Implementations;

public sealed class HealthDiagService : IHealthDiagService
{
    private readonly IDatabaseDiagnosticsRepository _diagnosticsRepository;

    public HealthDiagService(IDatabaseDiagnosticsRepository diagnosticsRepository)
    {
        _diagnosticsRepository = diagnosticsRepository;
    }

    public async Task<DatabaseHealthDto> CheckDatabaseHealthAsync(CancellationToken ct = default)
    {
        var connected = await _diagnosticsRepository.CanConnectAsync(ct);
        if (!connected)
        {
            return new DatabaseHealthDto(false, new Dictionary<string, int>());
        }

        var counts = await _diagnosticsRepository.GetCoreTableCountsAsync(ct);
        return new DatabaseHealthDto(true, counts);
    }
}
