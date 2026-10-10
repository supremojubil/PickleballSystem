using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PickleballSystem.Domain.Entities;

namespace PickleballSystem.Infrastructure.Persistence.Configurations;

public class BookingPriceLineConfiguration : IEntityTypeConfiguration<BookingPriceLine> {
    public void Configure(EntityTypeBuilder<BookingPriceLine> builder) {
        builder.ToTable("BookingPriceLines");

        builder.HasKey(line => line.Id);

        builder.Property(line => line.RateName).IsRequired().HasMaxLength(100);
        builder.Property(line => line.HourlyRate).HasPrecision(18, 2);
        builder.Property(line => line.Amount).HasPrecision(18, 2);

        builder.HasOne(line => line.Organization)
            .WithMany()
            .HasForeignKey(line => line.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(line => line.Booking)
            .WithMany(booking => booking.PriceLines)
            .HasForeignKey(line => line.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(line => line.BookingId);
    }
}
