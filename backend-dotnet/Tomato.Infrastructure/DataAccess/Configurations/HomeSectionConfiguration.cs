using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.Configurations;

public sealed class HomeSectionConfiguration : IEntityTypeConfiguration<HomeSection>
{
    public void Configure(EntityTypeBuilder<HomeSection> b)
    {
        b.ToTable("HomeSection");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.SectionKey).HasColumnName("sectionKey").IsRequired();
        b.Property(x => x.Title).HasColumnName("title").HasDefaultValue("");
        b.Property(x => x.Subtitle).HasColumnName("subtitle").HasDefaultValue("");
        b.Property(x => x.ConfigJson).HasColumnName("configJson").HasDefaultValue("{}");
        b.Property(x => x.IsVisible).HasColumnName("isVisible").HasDefaultValue(true);
        b.Property(x => x.OrderIndex).HasColumnName("orderIndex").HasDefaultValue(0);
        b.Property(x => x.UpdatedAt).HasColumnName("updatedAt");

        b.HasIndex(x => x.SectionKey).IsUnique();
    }
}
