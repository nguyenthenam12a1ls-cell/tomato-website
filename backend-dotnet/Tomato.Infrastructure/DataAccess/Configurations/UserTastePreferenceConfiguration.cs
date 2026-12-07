using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.Configurations;

public sealed class UserTastePreferenceConfiguration : IEntityTypeConfiguration<UserTastePreference>
{
    public void Configure(EntityTypeBuilder<UserTastePreference> b)
    {
        b.ToTable("UserTastePreference");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.UserId).HasColumnName("userId");
        b.Property(x => x.SpicyTolerance).HasColumnName("spicyTolerance").HasDefaultValue(1);
        b.Property(x => x.IsVegetarian).HasColumnName("isVegetarian").HasDefaultValue(false);
        b.Property(x => x.DislikedIngredients).HasColumnName("dislikedIngredients").HasDefaultValue("[]");
        b.Property(x => x.Allergens).HasColumnName("allergens").HasDefaultValue("[]");
        b.Property(x => x.PreferredDiets).HasColumnName("preferredDiets").HasDefaultValue("[]");
        b.Property(x => x.CreatedAt).HasColumnName("createdAt");
        b.Property(x => x.UpdatedAt).HasColumnName("updatedAt");

        b.HasOne(x => x.User)
            .WithOne(u => u.TastePreference)
            .HasForeignKey<UserTastePreference>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => x.UserId).IsUnique();
    }
}
