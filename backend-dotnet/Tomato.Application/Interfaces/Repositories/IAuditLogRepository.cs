using Tomato.Application.DTOs.Responses;
using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public interface IAuditLogRepository
{
    Task LogActionAsync(
        int? actorId,
        string actorRole,
        string action,
        string entity,
        string entityId,
        object? metadata = null,
        CancellationToken ct = default);
}
