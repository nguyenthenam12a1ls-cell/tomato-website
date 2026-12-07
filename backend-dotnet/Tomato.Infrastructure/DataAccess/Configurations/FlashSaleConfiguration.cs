using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.Configurations;

public sealed class FlashSaleConfiguration : IEntityTypeConfiguration<FlashSale>
{
    public void Configure(EntityTypeBuilder<FlashSale> b)
    {
        b.ToTable("FlashSale");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.FoodId).HasColumnName("foodId");
        b.Property(x => x.DiscountPercent).HasColumnName("discountPercent").HasColumnType("double precision");
        b.Property(x => x.SalePrice).HasColumnName("salePrice").HasColumnType("double precision");
        b.Property(x => x.EndsAt).HasColumnName("endsAt");
        b.Property(x => x.IsActive).HasColumnName("isActive").HasDefaultValue(true);
        b.Property(x => x.CreatedAt).HasColumnName("createdAt");

        b.HasOne(x => x.Food).WithMany(f => f.FlashSales).HasForeignKey(x => x.FoodId).OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => x.FoodId).IsUnique();
    }
}
