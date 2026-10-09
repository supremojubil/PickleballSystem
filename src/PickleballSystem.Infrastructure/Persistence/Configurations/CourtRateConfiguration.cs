using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PickleballSystem.Domain.Entities;

namespace PickleballSystem.Infrastructure.Persistence.Configurations;

public class CourtRateConfiguration : IEntityTypeConfiguration<CourtRate> {
    public void Configure(EntityTypeBuilder<CourtRate> builder) {
        builder.ToTable("CourtRates");

        builder.HasKey(rate => rate.Id);

        builder.Property(rate => rate.Name).IsRequired().HasMaxLength(100);
        builder.Property(rate => rate.Audience).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(rate => rate.HourlyRate).HasPrecision(18, 2);

        builder.HasOne(rate => rate.Organization)
            .WithMany()
            .HasForeignKey(rate => rate.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(rate => rate.Branch)
            .WithMany()
            .HasForeignKey(rate => rate.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(rate => rate.Court)
            .WithMany()
            .HasForeignKey(rate => rate.CourtId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(rate => new { rate.BranchId, rate.IsActive });
        builder.HasIndex(rate => rate.CourtId);
        builder.HasIndex(rate => rate.OrganizationId);
    }
}
