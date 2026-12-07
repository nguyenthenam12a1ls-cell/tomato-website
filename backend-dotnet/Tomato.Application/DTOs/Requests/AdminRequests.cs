using System.Text.Json;

namespace Tomato.Application.DTOs.Requests;

public sealed class AdminUsersQueryRequest
{
    public int Page { get; set; } = 1;
    public int Limit { get; set; } = 15;
    public string? Search { get; set; }
    public string? Role { get; set; }
    public string? Status { get; set; }
}

public sealed class UpdateUserRoleRequest
{
    public string Role { get; set; } = string.Empty;
}

public sealed class UpdateUserStatusRequest
{
    public string Status { get; set; } = string.Empty;
}

public sealed class AssignRestaurantOwnerRequest
{
    public int? OwnerId { get; set; }
}

public sealed class ReviewPartnerApprovalRequest
{
    public string Decision { get; set; } = string.Empty;
    public string? Reason { get; set; }
}

public sealed class AdminOrdersQueryRequest
{
    public int Page { get; set; } = 1;
    public int Limit { get; set; } = 15;
    public string? Search { get; set; }
    public string? Status { get; set; }
    public string? PaymentStatus { get; set; }
    public string? PaymentMethod { get; set; }
}

public sealed class UpdateOrderPaymentStatusRequest
{
    public string PaymentStatus { get; set; } = string.Empty;
}

public sealed class RefundOrderRequest
{
    public string? Reason { get; set; }
    public double? Amount { get; set; }
}

public sealed class AdminReviewsQueryRequest
{
    public int Page { get; set; } = 1;
    public int Limit { get; set; } = 15;
    public string? Search { get; set; }
    public int? Rating { get; set; }
}

public sealed class AuditLogsQueryRequest
{
    public int Page { get; set; } = 1;
    public int Limit { get; set; } = 20;
    public string? Entity { get; set; }
    public string? Action { get; set; }
    public string? Search { get; set; }
}
