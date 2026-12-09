using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.Configurations;

public sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> b)
    {
        b.ToTable("OrderItem");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.OrderId).HasColumnName("orderId");
        b.Property(x => x.FoodId).HasColumnName("foodId");
        b.Property(x => x.FoodName).HasColumnName("foodName").IsRequired();
        b.Property(x => x.BasePrice).HasColumnName("basePrice").HasColumnType("double precision").HasDefaultValue(0);
        b.Property(x => x.FoodPrice).HasColumnName("foodPrice").HasColumnType("double precision");
        b.Property(x => x.Quantity).HasColumnName("quantity");
        b.Property(x => x.OptionsSummary).HasColumnName("optionsSummary").HasDefaultValue(string.Empty);
        b.Property(x => x.OptionsJson).HasColumnName("optionsJson").HasDefaultValue("{}");
        b.Property(x => x.CreatedAt).HasColumnName("createdAt");

        b.HasOne(x => x.Order).WithMany(o => o.Items).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Food).WithMany(f => f.OrderItems).HasForeignKey(x => x.FoodId).OnDelete(DeleteBehavior.SetNull);
    }
}
