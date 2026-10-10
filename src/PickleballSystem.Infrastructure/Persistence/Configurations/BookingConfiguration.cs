using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PickleballSystem.Domain.Entities;

namespace PickleballSystem.Infrastructure.Persistence.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking> {
    public void Configure(EntityTypeBuilder<Booking> builder) {
        builder.ToTable("Bookings");

        builder.HasKey(booking => booking.Id);

        builder.Property(booking => booking.BookingCode).IsRequired().HasMaxLength(20);
        builder.Property(booking => booking.TimeZoneId).IsRequired().HasMaxLength(64);
        builder.Property(booking => booking.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(booking => booking.Source).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(booking => booking.CurrencyCode).IsRequired().HasMaxLength(3);
        builder.Property(booking => booking.TotalAmount).HasPrecision(18, 2);
        builder.Property(booking => booking.Notes).HasMaxLength(500);
        builder.Property(booking => booking.CancellationReason).HasMaxLength(500);

        builder.HasOne(booking => booking.Organization)
            .WithMany()
            .HasForeignKey(booking => booking.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(booking => booking.Branch)
            .WithMany()
            .HasForeignKey(booking => booking.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(booking => booking.Court)
            .WithMany()
            .HasForeignKey(booking => booking.CourtId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(booking => booking.Customer)
            .WithMany()
            .HasForeignKey(booking => booking.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(booking => new { booking.OrganizationId, booking.BookingNumber }).IsUnique();
        builder.HasIndex(booking => new { booking.OrganizationId, booking.BookingCode }).IsUnique();

        builder.HasIndex(booking => new { booking.BranchId, booking.StartTimeUtc });
        builder.HasIndex(booking => new { booking.CourtId, booking.StartTimeUtc });
        builder.HasIndex(booking => booking.CustomerId);
        builder.HasIndex(booking => new { booking.OrganizationId, booking.Status });
    }
}
