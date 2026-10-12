using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Common;
using PickleballSystem.Application.Payments;
using PickleballSystem.Domain.Entities;
using PickleballSystem.Domain.Enums;
using PickleballSystem.Infrastructure.Persistence;

namespace PickleballSystem.Infrastructure.Services;

/// <summary>
/// Concurrency: every operation that changes how much money a booking holds first loads and
/// bumps the booking's BookingPaymentGuard, THEN reads the totals. If another request
/// changed the same booking in between, the guard UPDATE fails (concurrency token) and the
/// whole operation is retried with fresh totals, so a balance can never be overpaid by a race.
/// </summary>
public class PaymentService : IPaymentService {
    private const int MaxAttempts = 5;
    private const string BusyMessage = "The booking's payments were changed by another request. Please try again.";

    private readonly AppDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(AppDbContext dbContext, ICurrentUser currentUser, TimeProvider timeProvider, ILogger<PaymentService> logger) {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    // ------------------------------------------------------------------ queries

    public async Task<PagedResult<PaymentDto>> SearchAsync(PaymentSearchRequest request, CancellationToken cancellationToken) {
        IQueryable<Payment> query = ReadQuery();
        if (request.BookingId.HasValue) {
            var bookingId = request.BookingId.Value;
            query = query.Where(payment => payment.BookingId == bookingId);
        }
        if (request.CustomerId.HasValue) {
            var customerId = request.CustomerId.Value;
            query = query.Where(payment => payment.CustomerId == customerId);
        }
        if (request.BranchId.HasValue) {
            var branchId = request.BranchId.Value;
            query = query.Where(payment => payment.BranchId == branchId);
        }
        if (request.Status.HasValue) {
            var status = request.Status.Value;
            query = query.Where(payment => payment.Status == status);
        }
        if (request.Method.HasValue) {
            var method = request.Method.Value;
            query = query.Where(payment => payment.Method == method);
        }
        var totalCount = await query.CountAsync(cancellationToken);
        var payments = await query
            .OrderByDescending(payment => payment.CreatedAtUtc)
            .ThenByDescending(payment => payment.PaymentNumber)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PaymentDto> {
            Items = payments.Select(MapDto).ToList(),
            Page = request.Page,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<Result<PaymentDto>> GetPaymentAsync(Guid paymentId, CancellationToken cancellationToken) {
        var payment = await ReadQuery().FirstOrDefaultAsync(item => item.Id == paymentId, cancellationToken);
        if (payment is null) {
            return Result<PaymentDto>.NotFound("Payment not found.");
        }
        return Result<PaymentDto>.Ok(MapDto(payment));
    }

    // ------------------------------------------------------------------ record

    public async Task<Result<PaymentDto>> RecordPaymentAsync(CreatePaymentRequest request, CancellationToken cancellationToken) {
        var errors = ValidateMoney(request.Amount, request.Method, request.ReferenceNumber, referenceOptional: request.RecordAsPending);
        if (request.Method == PaymentMethod.OnlineGateway) {
            errors.Add("Online gateway payments are recorded by the gateway integration, not by staff.");
        }
        if (request.Method == PaymentMethod.Cash && request.RecordAsPending) {
            errors.Add("A cash payment cannot be pending.");
        }
        if (errors.Count > 0) {
            return Result<PaymentDto>.Invalid(errors.ToArray());
        }
        var amount = request.Amount!.Value;
        var idempotencyKey = Clean(request.IdempotencyKey);
        if (idempotencyKey is not null) {
            var replay = await TryReplayAsync(idempotencyKey, request, amount, cancellationToken);
            if (replay is not null) {
                return replay;
            }
        }

        for (var attempt = 1; attempt <= MaxAttempts; attempt++) {
            var booking = await _dbContext.Bookings.FirstOrDefaultAsync(item => item.Id == request.BookingId, cancellationToken);
            if (booking is null) {
                return Result<PaymentDto>.NotFound("Booking not found.");
            }
            if (booking.Status == BookingStatus.Cancelled || booking.Status == BookingStatus.NoShow) {
                return Result<PaymentDto>.Invalid($"Payments cannot be recorded for a {booking.Status} booking.");
            }
            // Guard first, totals second (see the class comment).
            await PrepareGuardAsync(booking.OrganizationId, booking.Id, cancellationToken);
            var summary = await LoadSummaryAsync(booking, cancellationToken);
            if (amount > summary.BalanceDue) {
                return Result<PaymentDto>.Invalid($"The amount exceeds the balance due ({summary.BalanceDue:N2} {booking.CurrencyCode}).");
            }
            var isPending = request.RecordAsPending;
            var number = await NextPaymentNumberAsync(booking.OrganizationId, cancellationToken);
            var receiptNumber = isPending ? (int?)null : await NextReceiptNumberAsync(booking.OrganizationId, cancellationToken);
            var payment = new Payment {
                // Taken from the booking, never from the request.
                OrganizationId = booking.OrganizationId,
                PaymentNumber = number,
                PaymentCode = FormatPaymentCode(number),
                BookingId = booking.Id,
                BranchId = booking.BranchId,
                CustomerId = booking.CustomerId,
                Amount = amount,
                Method = request.Method,
                Status = isPending ? PaymentStatus.Pending : PaymentStatus.Paid,
                ReferenceNumber = Clean(request.ReferenceNumber),
                ReceiptNumber = receiptNumber,
                ReceiptCode = receiptNumber.HasValue ? FormatReceiptCode(receiptNumber.Value) : null,
                PaidAtUtc = isPending ? null : Now(),
                Notes = Clean(request.Notes),
                IdempotencyKey = idempotencyKey,
                RecordedByUserId = _currentUser.UserId
            };
            _dbContext.Payments.Add(payment);
            if (!isPending) {
                ConfirmBookingIfFullyPaid(booking, summary.AmountPaid + amount);
            }
            try {
                await _dbContext.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("Payment {PaymentCode} of {Amount} recorded for booking {BookingCode}.", payment.PaymentCode, amount, booking.BookingCode);
                return await GetPaymentAsync(payment.Id, cancellationToken);
            }
            catch (DbUpdateConcurrencyException exception) {
                _dbContext.ChangeTracker.Clear();
                _logger.LogInformation(exception, "Payment attempt {Attempt} lost a concurrency race.", attempt);
            }
            catch (DbUpdateException exception) {
                _dbContext.ChangeTracker.Clear();
                _logger.LogWarning(exception, "Payment save failed on attempt {Attempt}.", attempt);

                if (idempotencyKey is not null) {
                    var replay = await TryReplayAsync(idempotencyKey, request, amount, cancellationToken);
                    if (replay is not null) {
                        return replay;
                    }
                }
            }
        }
        return Result<PaymentDto>.Conflict(BusyMessage);
    }

    // ------------------------------------------------------------------ confirm / fail / cancel

    public async Task<Result<PaymentDto>> ConfirmPaymentAsync(Guid paymentId, ConfirmPaymentRequest request, CancellationToken cancellationToken) {
        var header = await _dbContext.Payments
            .AsNoTracking()
            .Where(item => item.Id == paymentId)
            .Select(item => new { item.BookingId, item.OrganizationId })
            .FirstOrDefaultAsync(cancellationToken);
        if (header is null) {
            return Result<PaymentDto>.NotFound("Payment not found.");
        }
        for (var attempt = 1; attempt <= MaxAttempts; attempt++) {
            await PrepareGuardAsync(header.OrganizationId, header.BookingId, cancellationToken);
            var payment = await _dbContext.Payments.FirstOrDefaultAsync(item => item.Id == paymentId, cancellationToken);
            if (payment is null) {
                return Result<PaymentDto>.NotFound("Payment not found.");
            }
            if (payment.Status != PaymentStatus.Pending) {
                return Result<PaymentDto>.Invalid($"Only pending payments can be confirmed. This payment is {payment.Status}.");
            }
            var booking = await _dbContext.Bookings.FirstAsync(item => item.Id == payment.BookingId, cancellationToken);
            if (booking.Status == BookingStatus.Cancelled || booking.Status == BookingStatus.NoShow) {
                return Result<PaymentDto>.Invalid($"The booking is {booking.Status}, so this payment can no longer be confirmed.");
            }
            var reference = Clean(request.ReferenceNumber) ?? payment.ReferenceNumber;
            if (payment.Method != PaymentMethod.Cash && reference is null) {
                return Result<PaymentDto>.Invalid($"A reference number is required to confirm a {payment.Method} payment.");
            }
            var summary = await LoadSummaryAsync(booking, cancellationToken);
            if (payment.Amount > summary.BalanceDue) {
                return Result<PaymentDto>.Invalid($"The amount exceeds the balance due ({summary.BalanceDue:N2} {booking.CurrencyCode}).");
            }
            var receiptNumber = await NextReceiptNumberAsync(payment.OrganizationId, cancellationToken);
            payment.Status = PaymentStatus.Paid;
            payment.PaidAtUtc = Now();
            payment.ReferenceNumber = reference;
            payment.ReceiptNumber = receiptNumber;
            payment.ReceiptCode = FormatReceiptCode(receiptNumber);
            ConfirmBookingIfFullyPaid(booking, summary.AmountPaid + payment.Amount);
            try {
                await _dbContext.SaveChangesAsync(cancellationToken);
                return await GetPaymentAsync(payment.Id, cancellationToken);
            }
            catch (DbUpdateException exception) {
                // Concurrency race or receipt-number clash: retry with fresh data.
                _dbContext.ChangeTracker.Clear();
                _logger.LogInformation(exception, "Confirm attempt {Attempt} will be retried.", attempt);
            }
        }
        return Result<PaymentDto>.Conflict(BusyMessage);
    }

    public Task<Result<PaymentDto>> FailPaymentAsync(Guid paymentId, CancellationToken cancellationToken) {
        return CloseOpenPaymentAsync(paymentId, PaymentStatus.Failed, cancellationToken);
    }

    public Task<Result<PaymentDto>> CancelPaymentAsync(Guid paymentId, CancellationToken cancellationToken) {
        return CloseOpenPaymentAsync(paymentId, PaymentStatus.Cancelled, cancellationToken);
    }

    private async Task<Result<PaymentDto>> CloseOpenPaymentAsync(Guid paymentId, PaymentStatus newStatus, CancellationToken cancellationToken) {
        var payment = await _dbContext.Payments.FirstOrDefaultAsync(item => item.Id == paymentId, cancellationToken);
        if (payment is null) {
            return Result<PaymentDto>.NotFound("Payment not found.");
        }
        if (payment.Status != PaymentStatus.Pending) {
            return Result<PaymentDto>.Invalid($"Only pending payments can be marked {newStatus}. This payment is {payment.Status}.");
        }
        // No money moved, so no balance guard is needed.
        payment.Status = newStatus;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetPaymentAsync(payment.Id, cancellationToken);
    }

    // ------------------------------------------------------------------ refund

    public async Task<Result<PaymentDto>> RefundPaymentAsync(Guid paymentId, RefundPaymentRequest request, CancellationToken cancellationToken) {
        var header = await _dbContext.Payments
            .AsNoTracking()
            .Where(item => item.Id == paymentId)
            .Select(item => new { item.BookingId, item.OrganizationId, item.Method })
            .FirstOrDefaultAsync(cancellationToken);

        if (header is null) {
            return Result<PaymentDto>.NotFound("Payment not found.");
        }
        var refundMethod = request.Method ?? header.Method;
        var errors = ValidateMoney(request.Amount, refundMethod, request.ReferenceNumber, referenceOptional: false);
        if (refundMethod == PaymentMethod.OnlineGateway) {
            errors.Add("Online gateway refunds are processed by the gateway integration, not by staff.");
        }
        if (errors.Count > 0) {
            return Result<PaymentDto>.Invalid(errors.ToArray());
        }
        var amount = request.Amount!.Value;
        for (var attempt = 1; attempt <= MaxAttempts; attempt++) {
            await PrepareGuardAsync(header.OrganizationId, header.BookingId, cancellationToken);
            var payment = await _dbContext.Payments
                .Include(item => item.Refunds)
                .FirstOrDefaultAsync(item => item.Id == paymentId, cancellationToken);

            if (payment is null) {
                return Result<PaymentDto>.NotFound("Payment not found.");
            }
            if (payment.Status != PaymentStatus.Paid) {
                return Result<PaymentDto>.Invalid($"Only paid payments can be refunded. This payment is {payment.Status}.");
            }
            var refundedSoFar = payment.Refunds.Sum(item => item.Amount);
            var refundable = payment.Amount - refundedSoFar;
            if (amount > refundable) {
                return Result<PaymentDto>.Invalid($"The refund exceeds the refundable amount ({refundable:N2}).");
            }
            var refund = new PaymentRefund {
                OrganizationId = payment.OrganizationId,
                PaymentId = payment.Id,
                BookingId = payment.BookingId,
                Amount = amount,
                Method = refundMethod,
                ReferenceNumber = Clean(request.ReferenceNumber),
                Reason = request.Reason.Trim(),
                RefundedByUserId = _currentUser.UserId
            };
            _dbContext.PaymentRefunds.Add(refund);
            // The original payment is never deleted or edited; it only becomes Refunded once
            // every cent has been returned.
            if (refundedSoFar + amount == payment.Amount) {
                payment.Status = PaymentStatus.Refunded;
            }
            try {
                await _dbContext.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("Refund of {Amount} recorded for payment {PaymentCode}.", amount, payment.PaymentCode);
                return await GetPaymentAsync(payment.Id, cancellationToken);
            }
            catch (DbUpdateException exception) {
                _dbContext.ChangeTracker.Clear();
                _logger.LogInformation(exception, "Refund attempt {Attempt} will be retried.", attempt);
            }
        }
        return Result<PaymentDto>.Conflict(BusyMessage);
    }

    // ------------------------------------------------------------------ helpers

    private DateTime Now() {
        return _timeProvider.GetUtcNow().UtcDateTime;
    }

    private IQueryable<Payment> ReadQuery() {
        return _dbContext.Payments
            .AsNoTracking()
            .Include(payment => payment.Booking)
            .Include(payment => payment.Customer)
            .Include(payment => payment.Refunds);
    }

    /// <summary>Loads (or creates) the booking's guard and bumps its Version.</summary>
    private async Task PrepareGuardAsync(Guid organizationId, Guid bookingId, CancellationToken cancellationToken) {
        var guard = await _dbContext.BookingPaymentGuards.FirstOrDefaultAsync(item => item.BookingId == bookingId, cancellationToken);

        if (guard is null) {
            _dbContext.BookingPaymentGuards.Add(new BookingPaymentGuard {
                OrganizationId = organizationId,
                BookingId = bookingId,
                Version = Guid.NewGuid()
            });
        }
        else {
            guard.Version = Guid.NewGuid();
        }
    }

    private static void ConfirmBookingIfFullyPaid(Booking booking, decimal amountPaidAfter) {
        if (booking.Status == BookingStatus.Pending && amountPaidAfter >= booking.TotalAmount) {
            booking.Status = BookingStatus.Confirmed;
        }
    }

    private async Task<BookingPaymentSummary> LoadSummaryAsync(Booking booking, CancellationToken cancellationToken) {
        var totals = await PaymentTotals.LoadAsync(_dbContext, new List<Guid> { booking.Id }, cancellationToken);
        totals.TryGetValue(booking.Id, out var amounts);
        return BookingPaymentCalculator.Calculate(booking.Status, booking.TotalAmount, amounts.GrossPaid, amounts.Refunded);
    }

    private async Task<Result<PaymentDto>?> TryReplayAsync(string idempotencyKey, CreatePaymentRequest request, decimal amount, CancellationToken cancellationToken) {
        var existing = await ReadQuery().FirstOrDefaultAsync(item => item.IdempotencyKey == idempotencyKey, cancellationToken);
        if (existing is null) {
            return null;
        }

        var sameRequest = existing.BookingId == request.BookingId
            && existing.Amount == amount
            && existing.Method == request.Method;

        return sameRequest ? Result<PaymentDto>.Ok(MapDto(existing)) : Result<PaymentDto>.Conflict("This idempotency key was already used for a different payment.");
    }

    private async Task<int> NextPaymentNumberAsync(Guid organizationId, CancellationToken cancellationToken) {
        var last = await _dbContext.Payments
            .Where(item => item.OrganizationId == organizationId)
            .MaxAsync(item => (int?)item.PaymentNumber, cancellationToken);

        return (last ?? 0) + 1;
    }

    private async Task<int> NextReceiptNumberAsync(Guid organizationId, CancellationToken cancellationToken) {
        var last = await _dbContext.Payments
            .Where(item => item.OrganizationId == organizationId)
            .MaxAsync(item => item.ReceiptNumber, cancellationToken);

        return (last ?? 0) + 1;
    }

    private static List<string> ValidateMoney(decimal? amount, PaymentMethod method, string? referenceNumber, bool referenceOptional) {
        var errors = new List<string>();
        if (amount is null || amount.Value <= 0) {
            errors.Add("Amount must be greater than zero.");
        }
        else if (decimal.Round(amount.Value, 2) != amount.Value) {
            errors.Add("Amount can have at most 2 decimal places.");
        }
        if (!Enum.IsDefined(typeof(PaymentMethod), method)) {
            errors.Add("Method is not valid.");
        }
        else if (method != PaymentMethod.Cash && !referenceOptional && string.IsNullOrWhiteSpace(referenceNumber)) {
            errors.Add($"A reference number is required for {method} transactions.");
        }
        return errors;
    }

    private static string FormatPaymentCode(int number) {
        return $"P-{number:D6}";
    }

    private static string FormatReceiptCode(int number) {
        return $"R-{number:D6}";
    }

    private static string? Clean(string? value) {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static PaymentDto MapDto(Payment payment) {
        var refundedAmount = payment.Refunds.Sum(refund => refund.Amount);

        return new PaymentDto {
            Id = payment.Id,
            PaymentCode = payment.PaymentCode,
            BookingId = payment.BookingId,
            BookingCode = payment.Booking.BookingCode,
            CustomerId = payment.CustomerId,
            CustomerCode = payment.Customer.CustomerCode,
            CustomerName = $"{payment.Customer.FirstName} {payment.Customer.LastName}",
            BranchId = payment.BranchId,
            Amount = payment.Amount,
            Method = payment.Method,
            Status = payment.Status,
            ReferenceNumber = payment.ReferenceNumber,
            ReceiptCode = payment.ReceiptCode,
            PaidAtUtc = payment.PaidAtUtc,
            Notes = payment.Notes,
            RefundedAmount = refundedAmount,
            RefundableAmount = payment.Status == PaymentStatus.Paid ? payment.Amount - refundedAmount : 0m,
            CreatedAtUtc = payment.CreatedAtUtc,
            Refunds = payment.Refunds
                .OrderBy(refund => refund.CreatedAtUtc)
                .Select(refund => new PaymentRefundDto {
                    Id = refund.Id,
                    Amount = refund.Amount,
                    Method = refund.Method,
                    ReferenceNumber = refund.ReferenceNumber,
                    Reason = refund.Reason,
                    RefundedAtUtc = refund.CreatedAtUtc,
                    RefundedByUserId = refund.RefundedByUserId
                })
                .ToList()
        };
    }
}
