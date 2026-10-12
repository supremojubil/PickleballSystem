using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PickleballSystem.Domain.Entities;

namespace PickleballSystem.Infrastructure.Persistence.Configurations;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment> {
    public void Configure(EntityTypeBuilder<Payment> builder) {
        builder.ToTable("Payments");

        builder.HasKey(payment => payment.Id);

        builder.Property(payment => payment.PaymentCode).IsRequired().HasMaxLength(20);
        builder.Property(payment => payment.Amount).HasPrecision(18, 2);
        builder.Property(payment => payment.Method).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(payment => payment.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(payment => payment.ReferenceNumber).HasMaxLength(100);
        builder.Property(payment => payment.ReceiptCode).HasMaxLength(20);
        builder.Property(payment => payment.Notes).HasMaxLength(500);
        builder.Property(payment => payment.IdempotencyKey).HasMaxLength(64);

        // Financial records are never cascaded away.
        builder.HasOne(payment => payment.Organization)
            .WithMany()
            .HasForeignKey(payment => payment.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(payment => payment.Booking)
            .WithMany()
            .HasForeignKey(payment => payment.BookingId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(payment => payment.Customer)
            .WithMany()
            .HasForeignKey(payment => payment.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Branch>()
            .WithMany()
            .HasForeignKey(payment => payment.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        // Unique numbers, receipts and idempotency keys (MySQL allows many NULLs in a unique index).
        builder.HasIndex(payment => new { payment.OrganizationId, payment.PaymentNumber }).IsUnique();
        builder.HasIndex(payment => new { payment.OrganizationId, payment.PaymentCode }).IsUnique();
        builder.HasIndex(payment => new { payment.OrganizationId, payment.ReceiptNumber }).IsUnique();
        builder.HasIndex(payment => new { payment.OrganizationId, payment.IdempotencyKey }).IsUnique();

        builder.HasIndex(payment => payment.BookingId);
        builder.HasIndex(payment => payment.CustomerId);
        builder.HasIndex(payment => new { payment.BranchId, payment.PaidAtUtc });
        builder.HasIndex(payment => new { payment.OrganizationId, payment.Status });
    }
}
