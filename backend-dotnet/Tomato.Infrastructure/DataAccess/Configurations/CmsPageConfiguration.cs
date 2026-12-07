using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.Configurations;

public sealed class CmsPageConfiguration : IEntityTypeConfiguration<CmsPage>
{
    public void Configure(EntityTypeBuilder<CmsPage> b)
    {
        b.ToTable("CmsPage");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Slug).HasColumnName("slug").IsRequired();
        b.Property(x => x.Title).HasColumnName("title").IsRequired();
        b.Property(x => x.Summary).HasColumnName("summary").HasDefaultValue("");
        b.Property(x => x.Content).HasColumnName("content").IsRequired();
        b.Property(x => x.Status).HasColumnName("status").HasDefaultValue("published");
        b.Property(x => x.PublishedAt).HasColumnName("publishedAt");
        b.Property(x => x.SeoTitle).HasColumnName("seoTitle").HasDefaultValue("");
        b.Property(x => x.SeoDescription).HasColumnName("seoDescription").HasDefaultValue("");
        b.Property(x => x.CreatedAt).HasColumnName("createdAt");
        b.Property(x => x.UpdatedAt).HasColumnName("updatedAt");

        b.HasIndex(x => x.Slug).IsUnique();
    }
}
