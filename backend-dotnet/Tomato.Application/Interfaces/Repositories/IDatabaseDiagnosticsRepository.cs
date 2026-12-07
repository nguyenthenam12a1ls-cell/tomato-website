namespace Tomato.Application.Interfaces.Repositories;

public interface IDatabaseDiagnosticsRepository
{
    Task<bool> CanConnectAsync(CancellationToken ct = default);
    Task<IReadOnlyDictionary<string, int>> GetCoreTableCountsAsync(CancellationToken ct = default);
}
