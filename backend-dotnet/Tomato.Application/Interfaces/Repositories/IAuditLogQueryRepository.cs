using Tomato.Application.DTOs.Responses;
using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public interface IAuditLogQueryRepository
{
    Task<(IReadOnlyList<AuditLogItemDto> Items, int Total)> FindPaginatedAsync(
        int page, int limit, string? entity, string? action, string? search, CancellationToken ct = default);
}
