using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.Configurations;

public sealed class VoucherConfiguration : IEntityTypeConfiguration<Voucher>
{
    public void Configure(EntityTypeBuilder<Voucher> b)
    {
        b.ToTable("Voucher");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Code).HasColumnName("code").IsRequired();
        b.Property(x => x.Discount).HasColumnName("discount").HasColumnType("double precision");
        b.Property(x => x.DiscountType).HasColumnName("discountType").HasDefaultValue("percent");
        b.Property(x => x.MinOrder).HasColumnName("minOrder").HasColumnType("double precision").HasDefaultValue(0d);
        b.Property(x => x.MaxUses).HasColumnName("maxUses").HasDefaultValue(100);
        b.Property(x => x.UsedCount).HasColumnName("usedCount").HasDefaultValue(0);
        b.Property(x => x.ExpiresAt).HasColumnName("expiresAt");
        b.Property(x => x.IsActive).HasColumnName("isActive").HasDefaultValue(true);
        b.Property(x => x.CreatedAt).HasColumnName("createdAt");

        b.HasIndex(x => x.Code).IsUnique();
    }
}
