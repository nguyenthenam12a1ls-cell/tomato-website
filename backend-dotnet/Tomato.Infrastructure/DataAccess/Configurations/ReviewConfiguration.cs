using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.Configurations;

public sealed class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> b)
    {
        b.ToTable("Review");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Rating).HasColumnName("rating");
        b.Property(x => x.Comment).HasColumnName("comment").IsRequired();
        b.Property(x => x.UserId).HasColumnName("userId");
        b.Property(x => x.FoodId).HasColumnName("foodId");
        b.Property(x => x.CreatedAt).HasColumnName("createdAt");

        b.HasOne(x => x.User).WithMany(u => u.Reviews).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Food).WithMany(f => f.Reviews).HasForeignKey(x => x.FoodId).OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => new { x.FoodId, x.CreatedAt });
    }
}
