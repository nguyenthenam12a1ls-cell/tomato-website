namespace Tomato.Application.Services.Interfaces;

public interface IHealthDiagService
{
    Task<DatabaseHealthDto> CheckDatabaseHealthAsync(CancellationToken ct = default);
}

public sealed record DatabaseHealthDto(bool Connected, IReadOnlyDictionary<string, int> TableCounts);
