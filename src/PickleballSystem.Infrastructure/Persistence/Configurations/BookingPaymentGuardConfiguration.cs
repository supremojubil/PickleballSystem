using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PickleballSystem.Domain.Entities;

namespace PickleballSystem.Infrastructure.Persistence.Configurations;

public class BookingPaymentGuardConfiguration : IEntityTypeConfiguration<BookingPaymentGuard> {
    public void Configure(EntityTypeBuilder<BookingPaymentGuard> builder) {
        builder.ToTable("BookingPaymentGuards");

        builder.HasKey(guard => guard.Id);

        // The optimistic-concurrency token: an UPDATE only succeeds if Version is unchanged.
        builder.Property(guard => guard.Version).IsConcurrencyToken();

        builder.HasOne(guard => guard.Organization)
            .WithMany()
            .HasForeignKey(guard => guard.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Booking>()
            .WithMany()
            .HasForeignKey(guard => guard.BookingId)
            .OnDelete(DeleteBehavior.Restrict);

        // At most one guard per booking. Two simultaneous "first payments" collide here.
        builder.HasIndex(guard => guard.BookingId).IsUnique();
    }
}
