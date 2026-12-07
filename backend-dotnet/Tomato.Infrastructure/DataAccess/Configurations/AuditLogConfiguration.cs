using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tomato.Domain.Entities;

namespace Tomato.Infrastructure.DataAccess.Configurations;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("AuditLog");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.ActorId).HasColumnName("actorId");
        b.Property(x => x.ActorRole).HasColumnName("actorRole").HasDefaultValue("");
        b.Property(x => x.Action).HasColumnName("action").IsRequired();
        b.Property(x => x.Entity).HasColumnName("entity").IsRequired();
        b.Property(x => x.EntityId).HasColumnName("entityId").HasDefaultValue("");
        b.Property(x => x.Metadata).HasColumnName("metadata").HasDefaultValue("{}");
        b.Property(x => x.CreatedAt).HasColumnName("createdAt");

        b.HasOne(x => x.Actor).WithMany(u => u.AuditLogs).HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.SetNull);

        b.HasIndex(x => new { x.Entity, x.CreatedAt });
        b.HasIndex(x => new { x.ActorId, x.CreatedAt });
    }
}
