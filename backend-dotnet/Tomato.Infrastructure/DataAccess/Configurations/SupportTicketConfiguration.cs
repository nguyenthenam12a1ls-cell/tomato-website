using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.Configurations;

public sealed class SupportTicketConfiguration : IEntityTypeConfiguration<SupportTicket>
{
    public void Configure(EntityTypeBuilder<SupportTicket> b)
    {
        b.ToTable("SupportTicket");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Type).HasColumnName("type").HasDefaultValue("complaint");
        b.Property(x => x.UserId).HasColumnName("userId");
        b.Property(x => x.Name).HasColumnName("name").HasDefaultValue("");
        b.Property(x => x.Email).HasColumnName("email").HasDefaultValue("");
        b.Property(x => x.OrderId).HasColumnName("orderId");
        b.Property(x => x.RestaurantId).HasColumnName("restaurantId");
        b.Property(x => x.ReviewId).HasColumnName("reviewId");
        b.Property(x => x.Subject).HasColumnName("subject").IsRequired();
        b.Property(x => x.Description).HasColumnName("description").IsRequired();
        b.Property(x => x.Status).HasColumnName("status").HasDefaultValue("open");
        b.Property(x => x.ResolutionNote).HasColumnName("resolutionNote").HasDefaultValue("");
        b.Property(x => x.ResolvedById).HasColumnName("resolvedById");
        b.Property(x => x.ResolvedAt).HasColumnName("resolvedAt");
        b.Property(x => x.CreatedAt).HasColumnName("createdAt");
        b.Property(x => x.UpdatedAt).HasColumnName("updatedAt");

        b.HasIndex(x => new { x.Status, x.Type, x.CreatedAt });
    }
}
