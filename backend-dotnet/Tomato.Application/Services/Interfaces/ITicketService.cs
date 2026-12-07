using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface ITicketService
{
    Task<SupportTicketDto> CreatePublicContactAsync(CreatePublicContactRequest request, CancellationToken ct = default);
    Task<SupportTicketDto> CreateCustomerTicketAsync(int userId, CreateCustomerTicketRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<SupportTicketDto>> ListMyTicketsAsync(int userId, CancellationToken ct = default);
    Task<PagedItemsResult<SupportTicketDto>> ListAdminTicketsAsync(AdminTicketsQueryRequest query, CancellationToken ct = default);
    Task<SupportTicketDto> ResolveTicketAsync(int actorId, int ticketId, ResolveTicketRequest request, CancellationToken ct = default);
}
