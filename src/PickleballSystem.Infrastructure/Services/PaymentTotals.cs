using Microsoft.EntityFrameworkCore;
using PickleballSystem.Domain.Enums;
using PickleballSystem.Infrastructure.Persistence;

namespace PickleballSystem.Infrastructure.Services;

/// <summary>
/// Sums the money received and refunded per booking. Only Paid and Refunded payments count
/// as received; Pending, Failed and Cancelled payments never do.
/// </summary>
internal static class PaymentTotals
{
    public static async Task<Dictionary<Guid, (decimal GrossPaid, decimal Refunded)>> LoadAsync(
        AppDbContext dbContext,
        List<Guid> bookingIds,
        CancellationToken cancellationToken)
    {
        var paid = await dbContext.Payments
            .AsNoTracking()
            .Where(payment => bookingIds.Contains(payment.BookingId)
                && (payment.Status == PaymentStatus.Paid || payment.Status == PaymentStatus.Refunded))
            .GroupBy(payment => payment.BookingId)
            .Select(group => new { BookingId = group.Key, Total = group.Sum(payment => payment.Amount) })
            .ToListAsync(cancellationToken);

        var refunded = await dbContext.PaymentRefunds
            .AsNoTracking()
            .Where(refund => bookingIds.Contains(refund.BookingId))
            .GroupBy(refund => refund.BookingId)
            .Select(group => new { BookingId = group.Key, Total = group.Sum(refund => refund.Amount) })
            .ToListAsync(cancellationToken);

        var result = new Dictionary<Guid, (decimal GrossPaid, decimal Refunded)>();

        foreach (var item in paid)
        {
            result[item.BookingId] = (item.Total, 0m);
        }

        foreach (var item in refunded)
        {
            result.TryGetValue(item.BookingId, out var current);
            result[item.BookingId] = (current.GrossPaid, item.Total);
        }

        return result;
    }
}
