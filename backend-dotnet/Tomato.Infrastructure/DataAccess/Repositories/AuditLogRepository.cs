using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly TomatoDbContext _db;
    private readonly ILogger<AuditLogRepository> _logger;

    public AuditLogRepository(TomatoDbContext db, ILogger<AuditLogRepository> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task LogActionAsync(
        int? actorId,
        string actorRole,
        string action,
        string entity,
        string entityId,
        object? metadata = null,
        CancellationToken ct = default)
    {
        try
        {
            var serialized = metadata switch
            {
                null => "{}",
                string s => s,
                _ => JsonSerializer.Serialize(metadata)
            };

            await _db.AuditLogs.AddAsync(new AuditLog
            {
                ActorId = actorId,
                ActorRole = actorRole ?? string.Empty,
                Action = action,
                Entity = entity,
                EntityId = entityId ?? string.Empty,
                Metadata = serialized,
                CreatedAt = DateTime.UtcNow
            }, ct);
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[AuditLog] Failed to record action {Action} on {Entity}:{EntityId}", action, entity, entityId);
        }
    }
}
