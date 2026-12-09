using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Domain.Entities;

namespace Tomato.Application.Mappings;

public static class Phase2Mappings
{
    public static VoucherDto ToDto(this Voucher voucher)
    {
        return new(
        voucher.Id,
        voucher.Code,
        voucher.Discount,
        voucher.DiscountType,
        voucher.MinOrder,
        voucher.MaxUses,
        voucher.UsedCount,
        voucher.ExpiresAt,
        voucher.IsActive,
        voucher.CreatedAt);
    }

    public static WishlistItemDto ToDto(this Wishlist item)
    {
        return new(
        item.Id,
        item.UserId,
        item.FoodId,
        item.CreatedAt,
        item.Food is null
            ? null
            : new WishlistFoodDto(
                item.Food.Id,
                item.Food.Name,
                item.Food.Description,
                item.Food.Price,
                item.Food.Image,
                item.Food.Category,
                item.Food.RestaurantId,
                item.Food.IsAvailable,
                item.Food.StockQuantity));
    }

    public static ReviewDto ToDto(this Review review)
    {
        return new(
        review.Id,
        review.Rating,
        review.Comment,
        review.UserId,
        review.FoodId,
        review.CreatedAt,
        review.User is null
            ? null
            : new ReviewUserSummaryDto(review.User.Name, review.User.Avatar));
    }

    public static OrderDto ToDto(this Order order)
    {
        var orderAddressDto = new OrderAddressDto
        {
            FirstName = order.FirstName,
            LastName = order.LastName,
            Email = order.Email,
            Street = order.Street,
            City = order.City,
            State = order.State,
            Zipcode = order.Zipcode,
            Country = order.Country,
            Phone = order.Phone
        };
        return new(
        order.Id,
        order.UserId,
        order.RestaurantId,
        order.Amount,
        order.Subtotal,
        order.DeliveryFee,
        order.VatAmount,
        order.DiscountAmount,
        order.VoucherCode,
        order.Status,
        order.Payment,
        order.PaymentStatus,
        order.PaymentMethod,
        order.PaymentTransactionId,
        order.IdempotencyKey,
        order.OriginalAmount,
        order.Currency,
        order.Note,
        order.CancelledAt,
        order.CancelReason,
        order.RefundReason,
        order.RefundedAmount,
        order.RefundedAt,
        order.FirstName,
        order.LastName,
        order.Email,
        order.Street,
        order.City,
        order.State,
        order.Zipcode,
        order.Country,
        order.Phone,
        order.CreatedAt,
        order.UpdatedAt,
        orderAddressDto,
        order.Items.Select(i => new OrderItemDto(
            i.Id,
            i.OrderId,
            i.FoodId,
            i.FoodName,
            i.FoodPrice,
            i.Quantity,
            i.CreatedAt,
            i.FoodName,
            i.FoodPrice,
            i.BasePrice > 0 ? i.BasePrice : i.FoodPrice,
            i.OptionsSummary,
            i.OptionsJson)).ToList());
    }
}
