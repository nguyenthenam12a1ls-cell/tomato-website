using System.Text.Json;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Domain.Entities;

namespace Tomato.Application.Mappings;

public static class Phase4Mappings
{
    public static DateTime? ToUtc(this DateTime? value)
    {
        return value.HasValue
        ? value.Value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
            : value.Value.ToUniversalTime()
        : null;
    }

    public static AdminOrderDto ToAdminDto(this AdminOrderListRow row)
    {
        var baseDto = row.Order.ToDto();
        return new AdminOrderDto(
            baseDto.Id,
            baseDto.UserId,
            baseDto.RestaurantId,
            baseDto.Amount,
            baseDto.Subtotal,
            baseDto.DeliveryFee,
            baseDto.VatAmount,
            baseDto.DiscountAmount,
            baseDto.VoucherCode,
            baseDto.Status,
            baseDto.Payment,
            baseDto.PaymentStatus,
            baseDto.PaymentMethod,
            baseDto.PaymentTransactionId,
            baseDto.IdempotencyKey,
            baseDto.OriginalAmount,
            baseDto.Currency,
            baseDto.Note,
            baseDto.CancelledAt,
            baseDto.CancelReason,
            baseDto.RefundReason,
            baseDto.RefundedAmount,
            baseDto.RefundedAt,
            baseDto.FirstName,
            baseDto.LastName,
            baseDto.Email,
            baseDto.Street,
            baseDto.City,
            baseDto.State,
            baseDto.Zipcode,
            baseDto.Country,
            baseDto.Phone,
            baseDto.CreatedAt,
            baseDto.UpdatedAt,
            baseDto.Address,
            baseDto.Items,
            row.User,
            row.Restaurant);
    }

    public static BannerDto ToDto(this Banner b)
    {
        return new(
        b.Id,
        b.Title,
        b.Subtitle,
        b.CtaText,
        b.Image,
        b.Link,
        b.Position,
        b.Status,
        b.PublishedAt,
        b.ExpiresAt,
        b.IsActive,
        b.OrderIndex,
        b.CreatedAt,
        b.UpdatedAt);
    }

    public static CampaignDto ToDto(this Campaign c)
    {
        return new(
        c.Id,
        c.Name,
        c.Slug,
        c.Description,
        c.Status,
        c.StartsAt,
        c.EndsAt,
        c.BannerId,
        c.CreatedAt,
        c.UpdatedAt);
    }

    public static CmsPageDto ToDto(this CmsPage p)
    {
        return new(
        p.Id,
        p.Slug,
        p.Title,
        p.Summary,
        p.Content,
        p.Status,
        p.PublishedAt,
        p.SeoTitle,
        p.SeoDescription,
        p.CreatedAt,
        p.UpdatedAt);
    }

    public static HomeSectionDto ToDto(this HomeSection s)
    {
        return new(
        s.Id,
        s.SectionKey,
        s.Title,
        s.Subtitle,
        s.ConfigJson,
        ParseConfigObject(s.ConfigJson),
        s.IsVisible,
        s.OrderIndex,
        s.UpdatedAt);
    }

    public static FaqItemDto ToDto(this FaqItem f)
    {
        return new(
        f.Id,
        f.Question,
        f.Answer,
        f.Category,
        f.OrderIndex,
        f.Status,
        f.PublishedAt,
        f.CreatedAt,
        f.UpdatedAt);
    }

    public static SupportTicketDto ToDto(this SupportTicket t)
    {
        return new(
        t.Id,
        t.Type,
        t.UserId,
        t.Name,
        t.Email,
        t.OrderId,
        t.RestaurantId,
        t.ReviewId,
        t.Subject,
        t.Description,
        t.Status,
        t.ResolutionNote,
        t.ResolvedById,
        t.ResolvedAt,
        t.CreatedAt,
        t.UpdatedAt);
    }

    public static object ParseConfigObject(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return new Dictionary<string, object>();
        }
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(raw) ?? new Dictionary<string, JsonElement>();
        }
        catch
        {
            return new Dictionary<string, object>();
        }
    }
}
