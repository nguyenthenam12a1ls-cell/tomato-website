using Tomato.Application.DTOs.Responses;
using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public interface ITicketRepository
{
    Task<SupportTicket> CreateAsync(SupportTicket ticket, CancellationToken ct = default);
    Task<IReadOnlyList<SupportTicket>> FindByUserIdAsync(int userId, CancellationToken ct = default);
    Task<SupportTicket?> FindByIdAsync(int id, CancellationToken ct = default);
    Task<SupportTicket> UpdateAsync(SupportTicket ticket, CancellationToken ct = default);
    Task<(IReadOnlyList<SupportTicket> Items, int Total)> FindPaginatedAsync(
        int page, int limit, string? status, string? type, string? search, CancellationToken ct = default);
    Task<(int Id, int UserId, int? RestaurantId)?> FindOrderOwnerAsync(int orderId, CancellationToken ct = default);
}
