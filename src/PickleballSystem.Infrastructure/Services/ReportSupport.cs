using Microsoft.EntityFrameworkCore;
using PickleballSystem.Application.Common;
using PickleballSystem.Domain.Common;
using PickleballSystem.Domain.Entities;
using PickleballSystem.Domain.Enums;
using PickleballSystem.Infrastructure.Persistence;

namespace PickleballSystem.Infrastructure.Services;

internal sealed class MoneyTotals {
    public decimal Gross { get; set; }

    public decimal Refunded { get; set; }

    public int PaymentCount { get; set; }

    public int RefundCount { get; set; }

    public decimal Net {
        get { return Gross - Refunded; }
    }

    public void Add(MoneyTotals other) {
        Gross += other.Gross;
        Refunded += other.Refunded;
        PaymentCount += other.PaymentCount;
        RefundCount += other.RefundCount;
    }
}

/// <summary>
/// One branch and a range of its LOCAL days, with the matching UTC range [StartUtc, EndUtc).
/// Reports and the dashboard use each branch's own local day, so "today" at a branch is the
/// branch's today, not UTC's.
/// </summary>
internal sealed class BranchScope {
    public required Branch Branch { get; init; }

    public required TimeZoneInfo TimeZone { get; init; }

    public required DateOnly FromDate { get; init; }

    public required DateOnly ToDate { get; init; }

    public required DateTime StartUtc { get; init; }

    public required DateTime EndUtc { get; init; }

    public DateOnly LocalDate(DateTime utcTime) {
        return DateOnly.FromDateTime(BranchTime.ToLocal(utcTime, TimeZone));
    }

    public static BranchScope Create(Branch branch, DateOnly from, DateOnly to) {
        var timeZone = BranchTime.FindTimeZone(branch.TimeZoneId) ?? TimeZoneInfo.Utc;

        return new BranchScope {
            Branch = branch,
            TimeZone = timeZone,
            FromDate = from,
            ToDate = to,
            StartUtc = BranchTime.ToUtc(from.ToDateTime(TimeOnly.MinValue), timeZone),
            EndUtc = BranchTime.ToUtc(to.AddDays(1).ToDateTime(TimeOnly.MinValue), timeZone)
        };
    }
}

internal static class ReportSupport {
    public const int MaxRangeDays = 366;

    public const string NoOrganizationMessage =
        "Reports are only available to users that belong to an organization.";

    public static string? ValidateRange(DateOnly? from, DateOnly? to) {
        if (from is null || to is null) {
            return "From and To are required.";
        }

        if (to.Value < from.Value) {
            return "To must not be earlier than From.";
        }

        if (to.Value.DayNumber - from.Value.DayNumber + 1 > MaxRangeDays) {
            return $"A report can cover at most {MaxRangeDays} days.";
        }

        return null;
    }

    public static decimal Percent(decimal numerator, decimal denominator) {
        if (denominator <= 0) {
            return 0m;
        }

        return Math.Round(numerator * 100m / denominator, 2, MidpointRounding.AwayFromZero);
    }

    public static decimal ToHours(int minutes) {
        return Math.Round(minutes / 60m, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>Money-holding bookings: everything except cancelled and no-show.</summary>
    public static bool HoldsCourt(BookingStatus status) {
        return status != BookingStatus.Cancelled && status != BookingStatus.NoShow;
    }

    /// <summary>Opening minutes per weekday. A closed or missing day counts as 0.</summary>
    public static Dictionary<DayOfWeek, int> OpenMinutesByDay(IEnumerable<BranchOperatingHours> rows) {
        var result = new Dictionary<DayOfWeek, int>();

        foreach (var row in rows) {
            if (row.IsClosed || row.OpenTime is null || row.CloseTime is null) {
                result[row.DayOfWeek] = 0;
                continue;
            }

            var minutes = BranchTime.ClosingMinutes(row.CloseTime.Value) - RateSchedule.StartMinutes(row.OpenTime.Value);
            result[row.DayOfWeek] = Math.Max(minutes, 0);
        }

        return result;
    }

    public static int AvailableMinutes(Dictionary<DayOfWeek, int> openMinutes, DateOnly from, DateOnly to) {
        var total = 0;

        for (var date = from; date <= to; date = date.AddDays(1)) {
            if (openMinutes.TryGetValue(date.DayOfWeek, out var minutes)) {
                total += minutes;
            }
        }

        return total;
    }

    public static MoneyTotals GetOrCreate(Dictionary<PaymentMethod, MoneyTotals> target, PaymentMethod method) {
        if (!target.TryGetValue(method, out var totals)) {
            totals = new MoneyTotals();
            target[method] = totals;
        }

        return totals;
    }

    /// <summary>
    /// Adds the money received and refunded at one branch in a UTC range to the per-method totals.
    /// Received = Paid and Refunded payments (by the time they were paid); refunded = refunds
    /// (by the time they were made).
    /// </summary>
    public static async Task AddRevenueAsync(AppDbContext dbContext, Guid branchId, DateTime startUtc, DateTime endUtc, Dictionary<PaymentMethod, MoneyTotals> target, CancellationToken cancellationToken) {
        var paid = await dbContext.Payments
            .AsNoTracking()
            .Where(payment => payment.BranchId == branchId
                && payment.PaidAtUtc >= startUtc
                && payment.PaidAtUtc < endUtc
                && (payment.Status == PaymentStatus.Paid || payment.Status == PaymentStatus.Refunded))
            .GroupBy(payment => payment.Method)
            .Select(group => new { Method = group.Key, Total = group.Sum(payment => payment.Amount), Count = group.Count() })
            .ToListAsync(cancellationToken);

        foreach (var item in paid) {
            var totals = GetOrCreate(target, item.Method);
            totals.Gross += item.Total;
            totals.PaymentCount += item.Count;
        }

        var refunded = await dbContext.PaymentRefunds
            .AsNoTracking()
            .Where(refund => refund.Payment.BranchId == branchId
                && refund.CreatedAtUtc >= startUtc
                && refund.CreatedAtUtc < endUtc)
            .GroupBy(refund => refund.Method)
            .Select(group => new { Method = group.Key, Total = group.Sum(refund => refund.Amount), Count = group.Count() })
            .ToListAsync(cancellationToken);

        foreach (var item in refunded) {
            var totals = GetOrCreate(target, item.Method);
            totals.Refunded += item.Total;
            totals.RefundCount += item.Count;
        }
    }
}
