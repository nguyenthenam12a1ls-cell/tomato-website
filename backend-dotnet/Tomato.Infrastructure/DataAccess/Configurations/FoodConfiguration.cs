using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.Configurations;

public sealed class FoodConfiguration : IEntityTypeConfiguration<Food>
{
    public void Configure(EntityTypeBuilder<Food> b)
    {
        b.ToTable("Food");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").IsRequired();
        b.Property(x => x.Description).HasColumnName("description").IsRequired();
        b.Property(x => x.Price).HasColumnName("price").HasColumnType("double precision");
        b.Property(x => x.Image).HasColumnName("image").IsRequired();
        b.Property(x => x.Category).HasColumnName("category").IsRequired();
        b.Property(x => x.RestaurantId).HasColumnName("restaurantId");
        b.Property(x => x.SpicyLevel).HasColumnName("spicyLevel").HasDefaultValue(0);
        b.Property(x => x.IsVegetarian).HasColumnName("isVegetarian").HasDefaultValue(false);
        b.Property(x => x.Calories).HasColumnName("calories").HasDefaultValue(0);
        b.Property(x => x.DietaryTags).HasColumnName("dietaryTags").HasDefaultValue("[]");
        b.Property(x => x.Allergens).HasColumnName("allergens").HasDefaultValue("[]");
        b.Property(x => x.CustomizationConfigJson).HasColumnName("customizationConfigJson").HasDefaultValue(string.Empty);
        b.Property(x => x.StockQuantity).HasColumnName("stockQuantity").HasDefaultValue(100);
        b.Property(x => x.IsAvailable).HasColumnName("isAvailable").HasDefaultValue(true);
        b.Property(x => x.CreatedAt).HasColumnName("createdAt");
        b.Property(x => x.UpdatedAt).HasColumnName("updatedAt");

        b.HasOne(x => x.Restaurant)
            .WithMany(r => r.Foods)
            .HasForeignKey(x => x.RestaurantId)
            .OnDelete(DeleteBehavior.SetNull);

        b.HasIndex(x => x.Category);
        b.HasIndex(x => x.RestaurantId);
    }
}
