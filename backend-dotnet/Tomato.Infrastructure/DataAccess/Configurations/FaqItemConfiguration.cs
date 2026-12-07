using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.Configurations;

public sealed class FaqItemConfiguration : IEntityTypeConfiguration<FaqItem>
{
    public void Configure(EntityTypeBuilder<FaqItem> b)
    {
        b.ToTable("FaqItem");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Question).HasColumnName("question").IsRequired();
        b.Property(x => x.Answer).HasColumnName("answer").IsRequired();
        b.Property(x => x.Category).HasColumnName("category").HasDefaultValue("Chung");
        b.Property(x => x.OrderIndex).HasColumnName("orderIndex").HasDefaultValue(0);
        b.Property(x => x.Status).HasColumnName("status").HasDefaultValue("published");
        b.Property(x => x.PublishedAt).HasColumnName("publishedAt");
        b.Property(x => x.CreatedAt).HasColumnName("createdAt");
        b.Property(x => x.UpdatedAt).HasColumnName("updatedAt");
    }
}
