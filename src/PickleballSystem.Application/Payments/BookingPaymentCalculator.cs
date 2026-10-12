using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Application.Payments;

public enum BookingPaymentStatus {
    Unpaid,
    PartiallyPaid,
    Paid,

    /// <summary>More money is held than the booking costs (for example after a cheaper reschedule).</summary>
    Overpaid
}

public class BookingPaymentSummary {
    public decimal TotalAmount { get; set; }

    /// <summary>Money received minus money refunded.</summary>
    public decimal AmountPaid { get; set; }

    public decimal BalanceDue { get; set; }

    public BookingPaymentStatus PaymentStatus { get; set; }

    /// <summary>Money that should be handed back: everything for a cancelled booking, or the overpayment.</summary>
    public decimal RefundDueAmount { get; set; }
}

/// <summary>
/// Pure payment arithmetic for a booking. Nothing here is stored: the summary is always
/// derived from the payments and refunds, so it can never go stale.
/// </summary>
public static class BookingPaymentCalculator {
    public static BookingPaymentSummary Calculate(BookingStatus bookingStatus, decimal totalAmount, decimal grossPaid, decimal refunded) {
        var amountPaid = grossPaid - refunded;
        var isClosedWithoutService = bookingStatus == BookingStatus.Cancelled || bookingStatus == BookingStatus.NoShow;

        var summary = new BookingPaymentSummary {
            TotalAmount = totalAmount,
            AmountPaid = amountPaid
        };

        if (amountPaid > totalAmount) {
            summary.PaymentStatus = BookingPaymentStatus.Overpaid;
        }
        else if (amountPaid == totalAmount) {
            summary.PaymentStatus = BookingPaymentStatus.Paid;
        }
        else if (amountPaid > 0) {
            summary.PaymentStatus = BookingPaymentStatus.PartiallyPaid;
        }
        else {
            summary.PaymentStatus = BookingPaymentStatus.Unpaid;
        }

        // A cancelled or no-show booking owes nothing more.
        summary.BalanceDue = isClosedWithoutService ? 0m : Math.Max(totalAmount - amountPaid, 0m);

        if (bookingStatus == BookingStatus.Cancelled) {
            summary.RefundDueAmount = Math.Max(amountPaid, 0m);
        }
        else if (summary.PaymentStatus == BookingPaymentStatus.Overpaid) {
            summary.RefundDueAmount = amountPaid - totalAmount;
        }

        return summary;
    }
}
