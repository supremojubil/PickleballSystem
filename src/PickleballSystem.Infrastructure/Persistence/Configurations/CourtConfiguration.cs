using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PickleballSystem.Domain.Entities;

namespace PickleballSystem.Infrastructure.Persistence.Configurations;

public class CourtConfiguration : IEntityTypeConfiguration<Court>
{
    public void Configure(EntityTypeBuilder<Court> builder)
    {
        builder.ToTable("Courts");

        builder.HasKey(court => court.Id);

        builder.Property(court => court.Name).IsRequired().HasMaxLength(100);
        builder.Property(court => court.Notes).HasMaxLength(500);

        // Enums are stored as readable text.
        builder.Property(court => court.CourtType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(court => court.Environment).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(court => court.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasOne(court => court.Organization)
            .WithMany()
            .HasForeignKey(court => court.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(court => court.Branch)
            .WithMany()
            .HasForeignKey(court => court.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(court => new { court.BranchId, court.Name }).IsUnique();
        builder.HasIndex(court => court.OrganizationId);
    }
}
