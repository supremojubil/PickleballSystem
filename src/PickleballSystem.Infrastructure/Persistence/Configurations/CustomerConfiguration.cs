using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PickleballSystem.Domain.Entities;

namespace PickleballSystem.Infrastructure.Persistence.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer> {
    public void Configure(EntityTypeBuilder<Customer> builder) {
        builder.ToTable("Customers");

        builder.HasKey(customer => customer.Id);

        builder.Property(customer => customer.CustomerCode).IsRequired().HasMaxLength(20);
        builder.Property(customer => customer.FirstName).IsRequired().HasMaxLength(75);
        builder.Property(customer => customer.LastName).IsRequired().HasMaxLength(75);
        builder.Property(customer => customer.ContactNumber).IsRequired().HasMaxLength(30);
        builder.Property(customer => customer.Email).HasMaxLength(256);
        builder.Property(customer => customer.Address).HasMaxLength(500);
        builder.Property(customer => customer.Notes).HasMaxLength(500);
        builder.Property(customer => customer.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasOne(customer => customer.Organization)
            .WithMany()
            .HasForeignKey(customer => customer.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        // The unique indexes are what really guarantee no duplicate numbers or emails,
        // even when two requests arrive at the same moment. MySQL allows many NULL emails.
        builder.HasIndex(customer => new { customer.OrganizationId, customer.CustomerNumber }).IsUnique();
        builder.HasIndex(customer => new { customer.OrganizationId, customer.CustomerCode }).IsUnique();
        builder.HasIndex(customer => new { customer.OrganizationId, customer.Email }).IsUnique();

        builder.HasIndex(customer => new { customer.OrganizationId, customer.LastName, customer.FirstName });
        builder.HasIndex(customer => new { customer.OrganizationId, customer.ContactNumber });
    }
}
