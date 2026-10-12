using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PickleballSystem.Domain.Entities;

namespace PickleballSystem.Infrastructure.Persistence.Configurations;

public class PaymentRefundConfiguration : IEntityTypeConfiguration<PaymentRefund> {
    public void Configure(EntityTypeBuilder<PaymentRefund> builder) {
        builder.ToTable("PaymentRefunds");

        builder.HasKey(refund => refund.Id);

        builder.Property(refund => refund.Amount).HasPrecision(18, 2);
        builder.Property(refund => refund.Method).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(refund => refund.ReferenceNumber).HasMaxLength(100);
        builder.Property(refund => refund.Reason).IsRequired().HasMaxLength(500);

        builder.HasOne(refund => refund.Organization)
            .WithMany()
            .HasForeignKey(refund => refund.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(refund => refund.Payment)
            .WithMany(payment => payment.Refunds)
            .HasForeignKey(refund => refund.PaymentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Booking>()
            .WithMany()
            .HasForeignKey(refund => refund.BookingId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(refund => refund.PaymentId);
        builder.HasIndex(refund => refund.BookingId);
    }
}
