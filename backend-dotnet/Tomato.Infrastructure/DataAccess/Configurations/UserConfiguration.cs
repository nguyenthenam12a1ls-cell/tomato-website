using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("User");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Name).HasColumnName("name").IsRequired();
        b.Property(x => x.Email).HasColumnName("email").IsRequired();
        b.Property(x => x.Password).HasColumnName("password");
        b.Property(x => x.GoogleId).HasColumnName("googleId");
        b.Property(x => x.Avatar).HasColumnName("avatar").HasDefaultValue("");
        b.Property(x => x.Phone).HasColumnName("phone").HasDefaultValue("");
        b.Property(x => x.Street).HasColumnName("street").HasDefaultValue("");
        b.Property(x => x.Ward).HasColumnName("ward").HasDefaultValue("");
        b.Property(x => x.Province).HasColumnName("province").HasDefaultValue("");
        b.Property(x => x.Country).HasColumnName("country").HasDefaultValue("");
        b.Property(x => x.Dob).HasColumnName("dob").HasDefaultValue("");
        b.Property(x => x.Gender).HasColumnName("gender").HasDefaultValue("");
        b.Property(x => x.Bio).HasColumnName("bio").HasDefaultValue("");
        b.Property(x => x.Role).HasColumnName("role").HasDefaultValue("user");
        b.Property(x => x.Status).HasColumnName("status").HasDefaultValue("active");
        b.Property(x => x.CreatedAt).HasColumnName("createdAt");
        b.Property(x => x.UpdatedAt).HasColumnName("updatedAt");

        b.HasIndex(x => x.Email).IsUnique();
        b.HasIndex(x => x.GoogleId).IsUnique();
    }
}
