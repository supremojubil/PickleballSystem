using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PickleballSystem.Domain.Entities;

namespace PickleballSystem.Infrastructure.Persistence.Configurations;

public class BookingSlotConfiguration : IEntityTypeConfiguration<BookingSlot> {
    public void Configure(EntityTypeBuilder<BookingSlot> builder) {
        builder.ToTable("BookingSlots");

        builder.HasKey(slot => slot.Id);

        builder.HasOne(slot => slot.Organization)
            .WithMany()
            .HasForeignKey(slot => slot.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(slot => slot.Booking)
            .WithMany(booking => booking.Slots)
            .HasForeignKey(slot => slot.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(slot => slot.Court)
            .WithMany()
            .HasForeignKey(slot => slot.CourtId)
            .OnDelete(DeleteBehavior.Restrict);

        // THE double-booking guard: one court, one 30-minute slot, one active booking.
        builder.HasIndex(slot => new { slot.CourtId, slot.SlotStartUtc }).IsUnique();

        builder.HasIndex(slot => slot.BookingId);
    }
}
