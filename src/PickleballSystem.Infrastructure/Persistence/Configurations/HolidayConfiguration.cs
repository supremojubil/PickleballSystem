using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PickleballSystem.Domain.Entities;

namespace PickleballSystem.Infrastructure.Persistence.Configurations;

public class HolidayConfiguration : IEntityTypeConfiguration<Holiday> {
    public void Configure(EntityTypeBuilder<Holiday> builder) {
        builder.ToTable("Holidays");

        builder.HasKey(holiday => holiday.Id);

        builder.Property(holiday => holiday.Name).IsRequired().HasMaxLength(100);

        builder.HasOne(holiday => holiday.Organization)
            .WithMany()
            .HasForeignKey(holiday => holiday.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(holiday => holiday.Branch)
            .WithMany()
            .HasForeignKey(holiday => holiday.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        // BranchId can be null (organization-wide), and MySQL does not enforce uniqueness
        // across NULLs, so duplicates are prevented in HolidayService instead.
        builder.HasIndex(holiday => new { holiday.OrganizationId, holiday.Date });
        builder.HasIndex(holiday => holiday.BranchId);
    }
}
