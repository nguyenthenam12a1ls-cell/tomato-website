using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.Configurations;

public sealed class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
{
    public void Configure(EntityTypeBuilder<SystemSetting> b)
    {
        b.ToTable("SystemSetting");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.Key).HasColumnName("key").IsRequired();
        b.Property(x => x.Value).HasColumnName("value").IsRequired();
        b.Property(x => x.Description).HasColumnName("description").HasDefaultValue("");
        b.Property(x => x.UpdatedAt).HasColumnName("updatedAt");

        b.HasIndex(x => x.Key).IsUnique();
    }
}
