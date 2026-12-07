using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.Configurations;

public sealed class WishlistConfiguration : IEntityTypeConfiguration<Wishlist>
{
    public void Configure(EntityTypeBuilder<Wishlist> b)
    {
        b.ToTable("Wishlist");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.UserId).HasColumnName("userId");
        b.Property(x => x.FoodId).HasColumnName("foodId");
        b.Property(x => x.CreatedAt).HasColumnName("createdAt");

        b.HasOne(x => x.User).WithMany(u => u.Wishlists).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Food).WithMany(f => f.Wishlists).HasForeignKey(x => x.FoodId).OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => new { x.UserId, x.FoodId }).IsUnique();
    }
}
