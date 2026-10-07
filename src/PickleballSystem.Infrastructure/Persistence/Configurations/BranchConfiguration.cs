using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PickleballSystem.Domain.Entities;

namespace PickleballSystem.Infrastructure.Persistence.Configurations;

public class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.ToTable("Branches");

        builder.HasKey(branch => branch.Id);

        builder.Property(branch => branch.Name).IsRequired().HasMaxLength(150);
        builder.Property(branch => branch.Code).IsRequired().HasMaxLength(20);
        builder.Property(branch => branch.Address).HasMaxLength(500);
        builder.Property(branch => branch.ContactPhone).HasMaxLength(30);
        builder.Property(branch => branch.TimeZoneId).IsRequired().HasMaxLength(64);

        builder.HasOne(branch => branch.Organization)
            .WithMany(organization => organization.Branches)
            .HasForeignKey(branch => branch.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        // Also serves queries filtered by OrganizationId (leftmost column).
        builder.HasIndex(branch => new { branch.OrganizationId, branch.Code }).IsUnique();
    }
}
