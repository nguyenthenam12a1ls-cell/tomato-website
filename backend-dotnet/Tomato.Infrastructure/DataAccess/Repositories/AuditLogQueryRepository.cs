using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed class AuditLogQueryRepository : IAuditLogQueryRepository
{
    private readonly TomatoDbContext _db;

    public AuditLogQueryRepository(TomatoDbContext db)
    {
        _db = db;
    }

    public async Task<(IReadOnlyList<AuditLogItemDto> Items, int Total)> FindPaginatedAsync(int page, int limit, string? entity, string? action, string? search, CancellationToken ct = default)
    {
        var query = _db.AuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(entity))
        {
            query = query.Where(a => a.Entity == entity);
        }
        if (!string.IsNullOrWhiteSpace(action))
        {
            var aLower = action.Trim().ToLower();
            query = query.Where(a => a.Action.ToLower().Contains(aLower));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim().ToLower();
            query = query.Where(a =>
                a.Action.ToLower().Contains(q) ||
                a.Entity.ToLower().Contains(q) ||
                a.EntityId.ToLower().Contains(q) ||
                a.Metadata.ToLower().Contains(q));
        }

        var total = await query.CountAsync(ct);
        var rows = await query
            .Include(a => a.Actor)
            .OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * limit)
            .Take(limit)
            .ToListAsync(ct);

        var items = rows.Select(a => new AuditLogItemDto(
            a.Id,
            a.ActorId,
            a.ActorRole,
            a.Action,
            a.Entity,
            a.EntityId,
            a.Metadata,
            a.CreatedAt,
            a.Actor is null ? null : new AuditLogActorDto(a.Actor.Id, a.Actor.Name, a.Actor.Email, a.Actor.Role)))
            .ToList();

        return (items, total);
    }
}
