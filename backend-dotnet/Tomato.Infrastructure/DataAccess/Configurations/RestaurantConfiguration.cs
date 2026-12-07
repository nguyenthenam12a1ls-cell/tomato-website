using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.Configurations;

public sealed class RestaurantConfiguration : IEntityTypeConfiguration<Restaurant>
{
    public void Configure(EntityTypeBuilder<Restaurant> b)
    {
        b.ToTable("Restaurant");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").IsRequired();
        b.Property(x => x.Description).HasColumnName("description").IsRequired();
        b.Property(x => x.Address).HasColumnName("address").IsRequired();
        b.Property(x => x.Province).HasColumnName("province").HasDefaultValue("");
        b.Property(x => x.District).HasColumnName("district").HasDefaultValue("");
        b.Property(x => x.Latitude).HasColumnName("latitude").HasColumnType("double precision");
        b.Property(x => x.Longitude).HasColumnName("longitude").HasColumnType("double precision");
        b.Property(x => x.Image).HasColumnName("image").IsRequired();
        b.Property(x => x.Logo).HasColumnName("logo").IsRequired();
        b.Property(x => x.Rating).HasColumnName("rating").HasColumnType("double precision").HasDefaultValue(0d);
        b.Property(x => x.DeliveryTime).HasColumnName("deliveryTime").HasDefaultValue("30-45'");
        b.Property(x => x.DeliveryFee).HasColumnName("deliveryFee").HasDefaultValue("15k ship");
        b.Property(x => x.Hours).HasColumnName("hours").HasDefaultValue("08:00-22:00");
        b.Property(x => x.CategoryMapping).HasColumnName("categoryMapping").HasDefaultValue("");
        b.Property(x => x.Tags).HasColumnName("tags").HasDefaultValue("[]");
        b.Property(x => x.IsOpen).HasColumnName("isOpen").HasDefaultValue(true);
        b.Property(x => x.CommissionRate).HasColumnName("commissionRate").HasColumnType("double precision").HasDefaultValue(15.0d);
        b.Property(x => x.ApprovalStatus).HasColumnName("approvalStatus").HasDefaultValue("approved");
        b.Property(x => x.ApprovedAt).HasColumnName("approvedAt");
        b.Property(x => x.RejectionReason).HasColumnName("rejectionReason").HasDefaultValue("");
        b.Property(x => x.BusinessLicense).HasColumnName("businessLicense").HasDefaultValue("");
        b.Property(x => x.OwnerId).HasColumnName("ownerId");
        b.Property(x => x.CreatedAt).HasColumnName("createdAt");
        b.Property(x => x.UpdatedAt).HasColumnName("updatedAt");

        b.HasOne(x => x.Owner)
            .WithOne(u => u.Restaurant)
            .HasForeignKey<Restaurant>(x => x.OwnerId)
            .OnDelete(DeleteBehavior.SetNull);

        b.HasIndex(x => x.OwnerId).IsUnique();
        b.HasIndex(x => new { x.Province, x.District });
    }
}
