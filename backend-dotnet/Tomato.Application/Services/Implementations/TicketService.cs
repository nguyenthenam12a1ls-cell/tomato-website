using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Mappings;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Constants;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;

namespace Tomato.Application.Services.Implementations;

public sealed class TicketService : ITicketService
{
    private static readonly HashSet<string> ValidTypes = new(StringComparer.Ordinal) { "complaint", "violation", "contact" };
    private static readonly HashSet<string> ValidStatuses = new(StringComparer.Ordinal) { "open", "in_review", "resolved", "rejected" };

    private readonly ITicketRepository _ticketRepository;
    private readonly IAuditLogRepository _auditLogRepository;

    public TicketService(ITicketRepository ticketRepository, IAuditLogRepository auditLogRepository)
    {
        _ticketRepository = ticketRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<SupportTicketDto> CreatePublicContactAsync(CreatePublicContactRequest request, CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        var email = request.Email.Trim();
        var subject = request.Subject.Trim();
        var desc = request.Description.Trim();
        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(subject) || string.IsNullOrEmpty(desc))
        {
            throw new BusinessRuleException("Vui lòng điền đầy đủ họ tên, email, tiêu đề và nội dung");
        }

        var now = DateTime.UtcNow;
        var supportTicket = new SupportTicket
        {
            Type = "contact",
            Name = name,
            Email = email,
            Subject = subject,
            Description = desc,
            Status = "open",
            CreatedAt = now,
            UpdatedAt = now
        };
        var created = await _ticketRepository.CreateAsync(supportTicket, ct);

        return created.ToDto();
    }

    public async Task<SupportTicketDto> CreateCustomerTicketAsync(int userId, CreateCustomerTicketRequest request, CancellationToken ct = default)
    {
        if (userId <= 0)
        {
            throw new UnauthorizedDomainException("Cần đăng nhập để gửi yêu cầu");
        }

        var type = request.Type is not null && ValidTypes.Contains(request.Type) ? request.Type : "complaint";
        var subject = request.Subject.Trim();
        var desc = request.Description.Trim();
        if (string.IsNullOrEmpty(subject) || string.IsNullOrEmpty(desc))
        {
            throw new BusinessRuleException("Tiêu đề và mô tả chi tiết là bắt buộc");
        }

        var restaurantId = request.RestaurantId;
        if (request.OrderId.HasValue && request.OrderId.Value > 0)
        {
            var owner = await _ticketRepository.FindOrderOwnerAsync(request.OrderId.Value, ct)
                ?? throw new EntityNotFoundException("Không tìm thấy đơn hàng");

            if (owner.UserId != userId)
            {
                throw new ForbiddenAccessException("Bạn không có quyền gửi khiếu nại cho đơn hàng này");
            }

            if (!restaurantId.HasValue && owner.RestaurantId.HasValue)
            {
                restaurantId = owner.RestaurantId;
            }
        }

        var now = DateTime.UtcNow;
        var supportTicket = new SupportTicket
        {
            Type = type,
            UserId = userId,
            Name = request.Name?.Trim() ?? string.Empty,
            Email = request.Email?.Trim() ?? string.Empty,
            OrderId = request.OrderId,
            RestaurantId = restaurantId,
            ReviewId = request.ReviewId,
            Subject = subject,
            Description = desc,
            Status = "open",
            CreatedAt = now,
            UpdatedAt = now
        };
        var created = await _ticketRepository.CreateAsync(supportTicket, ct);

        await _auditLogRepository.LogActionAsync(
            userId,
            UserRoles.User,
            "TICKET_CREATE",
            "SupportTicket",
            created.Id.ToString(),
            new { created.Type, created.OrderId },
            ct);

        return created.ToDto();
    }

    public async Task<IReadOnlyList<SupportTicketDto>> ListMyTicketsAsync(int userId, CancellationToken ct = default)
    {
        var items = await _ticketRepository.FindByUserIdAsync(userId, ct);
        return items.Select(t => t.ToDto()).ToList();
    }

    public async Task<PagedItemsResult<SupportTicketDto>> ListAdminTicketsAsync(AdminTicketsQueryRequest query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var limit = Math.Clamp(query.Limit, 1, 100);
        var (items, total) = await _ticketRepository.FindPaginatedAsync(page, limit, query.Status, query.Type, query.Search, ct);
        var paginationMeta = new PaginationMeta
            {
                Page = page,
                Limit = limit,
                Total = total,
                TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)limit))
            };

        return new PagedItemsResult<SupportTicketDto>(
            items.Select(t => t.ToDto()).ToList(),
            paginationMeta);
    }

    public async Task<SupportTicketDto> ResolveTicketAsync(int actorId, int ticketId, ResolveTicketRequest request, CancellationToken ct = default)
    {
        if (ticketId <= 0)
        {
            throw new BusinessRuleException("ID ticket không hợp lệ");
        }
        if (!string.IsNullOrWhiteSpace(request.Status) && !ValidStatuses.Contains(request.Status))
        {
            throw new BusinessRuleException("Trạng thái xử lý không hợp lệ");
        }

        var existing = await _ticketRepository.FindByIdAsync(ticketId, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy yêu cầu hỗ trợ / khiếu nại");

        var prevStatus = existing.Status;
        var nextStatus = string.IsNullOrWhiteSpace(request.Status) ? "resolved" : request.Status.Trim();
        existing.Status = nextStatus;
        existing.ResolutionNote = request.ResolutionNote?.Trim() ?? string.Empty;
        existing.ResolvedById = actorId;
        existing.ResolvedAt = DateTime.UtcNow;
        existing.UpdatedAt = DateTime.UtcNow;

        var updated = await _ticketRepository.UpdateAsync(existing, ct);

        await _auditLogRepository.LogActionAsync(
            actorId,
            UserRoles.Admin,
            "TICKET_RESOLVE",
            "SupportTicket",
            ticketId.ToString(),
            new { previousStatus = prevStatus, nextStatus, resolutionNote = existing.ResolutionNote },
            ct);

        return updated.ToDto();
    }
}
