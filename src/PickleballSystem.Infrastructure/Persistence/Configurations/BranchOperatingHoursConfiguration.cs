using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PickleballSystem.Domain.Entities;

namespace PickleballSystem.Infrastructure.Persistence.Configurations;

public class BranchOperatingHoursConfiguration : IEntityTypeConfiguration<BranchOperatingHours>
{
    public void Configure(EntityTypeBuilder<BranchOperatingHours> builder)
    {
        builder.ToTable("BranchOperatingHours");

        builder.HasKey(hours => hours.Id);

        builder.Property(hours => hours.DayOfWeek).HasConversion<string>().HasMaxLength(10).IsRequired();

        builder.HasOne(hours => hours.Organization)
            .WithMany()
            .HasForeignKey(hours => hours.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(hours => hours.Branch)
            .WithMany()
            .HasForeignKey(hours => hours.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(hours => new { hours.BranchId, hours.DayOfWeek }).IsUnique();
        builder.HasIndex(hours => hours.OrganizationId);
    }
}
