using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.Configurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> b)
    {
        b.ToTable("Order");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.UserId).HasColumnName("userId");
        b.Property(x => x.RestaurantId).HasColumnName("restaurantId");
        b.Property(x => x.Amount).HasColumnName("amount").HasColumnType("double precision");
        b.Property(x => x.Subtotal).HasColumnName("subtotal").HasColumnType("double precision").HasDefaultValue(0d);
        b.Property(x => x.DeliveryFee).HasColumnName("deliveryFee").HasColumnType("double precision").HasDefaultValue(0d);
        b.Property(x => x.VatAmount).HasColumnName("vatAmount").HasColumnType("double precision").HasDefaultValue(0d);
        b.Property(x => x.DiscountAmount).HasColumnName("discountAmount").HasColumnType("double precision").HasDefaultValue(0d);
        b.Property(x => x.VoucherCode).HasColumnName("voucherCode").HasDefaultValue("");
        b.Property(x => x.Status).HasColumnName("status").HasDefaultValue("Food Processing");
        b.Property(x => x.Payment).HasColumnName("payment").HasDefaultValue(false);
        b.Property(x => x.PaymentStatus).HasColumnName("paymentStatus").HasDefaultValue("pending");
        b.Property(x => x.PaymentMethod).HasColumnName("paymentMethod").HasDefaultValue("cod");
        b.Property(x => x.PaymentTransactionId).HasColumnName("paymentTransactionId");
        b.Property(x => x.IdempotencyKey).HasColumnName("idempotencyKey");
        b.Property(x => x.OriginalAmount).HasColumnName("originalAmount").HasColumnType("double precision");
        b.Property(x => x.Currency).HasColumnName("currency").HasDefaultValue("usd");
        b.Property(x => x.Note).HasColumnName("note").HasDefaultValue("");
        b.Property(x => x.CancelledAt).HasColumnName("cancelledAt");
        b.Property(x => x.CancelReason).HasColumnName("cancelReason").HasDefaultValue("");
        b.Property(x => x.RefundReason).HasColumnName("refundReason").HasDefaultValue("");
        b.Property(x => x.RefundedAmount).HasColumnName("refundedAmount").HasColumnType("double precision");
        b.Property(x => x.RefundedAt).HasColumnName("refundedAt");

        b.Property(x => x.FirstName).HasColumnName("firstName").IsRequired();
        b.Property(x => x.LastName).HasColumnName("lastName").IsRequired();
        b.Property(x => x.Email).HasColumnName("email").IsRequired();
        b.Property(x => x.Street).HasColumnName("street").IsRequired();
        b.Property(x => x.City).HasColumnName("city").IsRequired();
        b.Property(x => x.State).HasColumnName("state").IsRequired();
        b.Property(x => x.Zipcode).HasColumnName("zipcode").IsRequired();
        b.Property(x => x.Country).HasColumnName("country").IsRequired();
        b.Property(x => x.Phone).HasColumnName("phone").IsRequired();
        b.Property(x => x.CreatedAt).HasColumnName("createdAt");
        b.Property(x => x.UpdatedAt).HasColumnName("updatedAt");

        b.HasOne(x => x.User).WithMany(u => u.Orders).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Restaurant).WithMany(r => r.Orders).HasForeignKey(x => x.RestaurantId).OnDelete(DeleteBehavior.SetNull);

        b.HasIndex(x => x.IdempotencyKey).IsUnique();
        b.HasIndex(x => new { x.UserId, x.Status, x.CreatedAt });
        b.HasIndex(x => new { x.RestaurantId, x.Status, x.CreatedAt });
    }
}
