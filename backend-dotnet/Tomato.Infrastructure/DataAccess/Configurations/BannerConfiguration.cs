using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.Configurations;

public sealed class BannerConfiguration : IEntityTypeConfiguration<Banner>
{
    public void Configure(EntityTypeBuilder<Banner> b)
    {
        b.ToTable("Banner");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Title).HasColumnName("title").IsRequired();
        b.Property(x => x.Subtitle).HasColumnName("subtitle").HasDefaultValue("");
        b.Property(x => x.CtaText).HasColumnName("ctaText").HasDefaultValue("");
        b.Property(x => x.Image).HasColumnName("image").IsRequired();
        b.Property(x => x.Link).HasColumnName("link").HasDefaultValue("");
        b.Property(x => x.Position).HasColumnName("position").HasDefaultValue("home_top");
        b.Property(x => x.Status).HasColumnName("status").HasDefaultValue("published");
        b.Property(x => x.PublishedAt).HasColumnName("publishedAt");
        b.Property(x => x.ExpiresAt).HasColumnName("expiresAt");
        b.Property(x => x.IsActive).HasColumnName("isActive").HasDefaultValue(true);
        b.Property(x => x.OrderIndex).HasColumnName("orderIndex").HasDefaultValue(0);
        b.Property(x => x.CreatedAt).HasColumnName("createdAt");
        b.Property(x => x.UpdatedAt).HasColumnName("updatedAt");
    }
}
