using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.Configurations;

public sealed class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> b)
    {
        b.ToTable("CartItem");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.CartId).HasColumnName("cartId");
        b.Property(x => x.FoodId).HasColumnName("foodId");
        b.Property(x => x.OptionHash).HasColumnName("optionHash").HasDefaultValue("default");
        b.Property(x => x.OptionsJson).HasColumnName("optionsJson").HasDefaultValue("{}");
        b.Property(x => x.Quantity).HasColumnName("quantity").HasDefaultValue(1);
        b.Property(x => x.CreatedAt).HasColumnName("createdAt");
        b.Property(x => x.UpdatedAt).HasColumnName("updatedAt");

        b.HasOne(x => x.Cart).WithMany(c => c.Items).HasForeignKey(x => x.CartId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Food).WithMany(f => f.CartItems).HasForeignKey(x => x.FoodId).OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => new { x.CartId, x.FoodId, x.OptionHash }).IsUnique();
        b.HasIndex(x => x.CartId);
    }
}
