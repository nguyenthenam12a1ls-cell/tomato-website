using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Infrastructure.DataAccess.DbContext;

namespace Tomato.Infrastructure.DataAccess.Repositories;

public sealed class TicketRepository : ITicketRepository
{
    private readonly TomatoDbContext _db;

    public TicketRepository(TomatoDbContext db)
    {
        _db = db;
    }

    public async Task<SupportTicket> CreateAsync(SupportTicket ticket, CancellationToken ct = default)
    {
        await _db.SupportTickets.AddAsync(ticket, ct);
        await _db.SaveChangesAsync(ct);
        return ticket;
    }

    public async Task<IReadOnlyList<SupportTicket>> FindByUserIdAsync(int userId, CancellationToken ct = default)
    {
        return await _db.SupportTickets.AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<SupportTicket?> FindByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.SupportTickets.FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public async Task<SupportTicket> UpdateAsync(SupportTicket ticket, CancellationToken ct = default)
    {
        _db.SupportTickets.Update(ticket);
        await _db.SaveChangesAsync(ct);
        return ticket;
    }

    public async Task<(IReadOnlyList<SupportTicket> Items, int Total)> FindPaginatedAsync(int page, int limit, string? status, string? type, string? search, CancellationToken ct = default)
    {
        var query = _db.SupportTickets.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(t => t.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(type))
        {
            query = query.Where(t => t.Type == type);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim().ToLower();
            query = query.Where(t =>
                t.Subject.ToLower().Contains(q) ||
                t.Description.ToLower().Contains(q) ||
                t.Email.ToLower().Contains(q) ||
                t.Name.ToLower().Contains(q));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * limit)
            .Take(limit)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<(int Id, int UserId, int? RestaurantId)?> FindOrderOwnerAsync(int orderId, CancellationToken ct = default)
    {
        var row = await _db.Orders.AsNoTracking()
            .Where(o => o.Id == orderId)
            .Select(o => new { o.Id, o.UserId, o.RestaurantId })
            .FirstOrDefaultAsync(ct);
        return row is null ? null : (row.Id, row.UserId, row.RestaurantId);
    }
}
