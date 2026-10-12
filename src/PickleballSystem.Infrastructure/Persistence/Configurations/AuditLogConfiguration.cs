using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PickleballSystem.Domain.Entities;

namespace PickleballSystem.Infrastructure.Persistence.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog> {
    public void Configure(EntityTypeBuilder<AuditLog> builder) {
        builder.ToTable("AuditLogs");

        builder.HasKey(log => log.Id);

        builder.Property(log => log.UserEmail).HasMaxLength(256);
        builder.Property(log => log.Action).IsRequired().HasMaxLength(100);
        builder.Property(log => log.EntityType).HasMaxLength(100);
        builder.Property(log => log.EntityId).HasMaxLength(100);
        builder.Property(log => log.IpAddress).HasMaxLength(45);

        // Details is unbounded text (JSON). No foreign keys on purpose: the trail must
        // outlive the records and users it refers to.
        builder.HasIndex(log => new { log.OrganizationId, log.OccurredAtUtc });
        builder.HasIndex(log => new { log.OrganizationId, log.Action });
        builder.HasIndex(log => new { log.OrganizationId, log.EntityType, log.EntityId });
        builder.HasIndex(log => log.UserId);
    }
}
