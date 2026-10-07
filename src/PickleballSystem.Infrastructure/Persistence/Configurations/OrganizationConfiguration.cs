using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PickleballSystem.Domain.Entities;

namespace PickleballSystem.Infrastructure.Persistence.Configurations;

public class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.ToTable("Organizations");

        builder.HasKey(organization => organization.Id);

        builder.Property(organization => organization.Name).IsRequired().HasMaxLength(150);
        builder.Property(organization => organization.Slug).IsRequired().HasMaxLength(100);
        builder.Property(organization => organization.ContactEmail).HasMaxLength(256);
        builder.Property(organization => organization.ContactPhone).HasMaxLength(30);
        builder.Property(organization => organization.Address).HasMaxLength(500);
        builder.Property(organization => organization.CurrencyCode).IsRequired().HasMaxLength(3);
        builder.Property(organization => organization.TimeZoneId).IsRequired().HasMaxLength(64);

        builder.HasIndex(organization => organization.Slug).IsUnique();
    }
}
