using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.Configurations;

public sealed class VoucherUsageConfiguration : IEntityTypeConfiguration<VoucherUsage>
{
    public void Configure(EntityTypeBuilder<VoucherUsage> b)
    {
        b.ToTable("VoucherUsage");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.VoucherId).HasColumnName("voucherId");
        b.Property(x => x.UserId).HasColumnName("userId");
        b.Property(x => x.OrderId).HasColumnName("orderId");
        b.Property(x => x.UsedAt).HasColumnName("usedAt");

        b.HasOne(x => x.Voucher).WithMany(v => v.Usages).HasForeignKey(x => x.VoucherId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.User).WithMany(u => u.VoucherUsages).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => new { x.VoucherId, x.UserId }).IsUnique();
        b.HasIndex(x => x.UserId);
    }
}
