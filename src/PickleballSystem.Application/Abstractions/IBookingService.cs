using PickleballSystem.Application.Bookings;
using PickleballSystem.Application.Common;

namespace PickleballSystem.Application.Abstractions;

public interface IBookingService {
    Task<Result<PagedResult<BookingSummaryDto>>> SearchAsync(BookingSearchRequest request, CancellationToken cancellationToken);
    Task<Result<BookingDto>> GetBookingAsync(Guid bookingId, CancellationToken cancellationToken);
    Task<Result<BookingDto>> CreateBookingAsync(CreateBookingRequest request, CancellationToken cancellationToken);
    Task<Result<BookingDto>> UpdateBookingAsync(Guid bookingId, UpdateBookingRequest request, CancellationToken cancellationToken);
    Task<Result<BookingDto>> RescheduleBookingAsync(Guid bookingId, RescheduleBookingRequest request, CancellationToken cancellationToken);
    Task<Result<BookingDto>> ConfirmBookingAsync(Guid bookingId, CancellationToken cancellationToken);
    Task<Result<BookingDto>> CheckInAsync(Guid bookingId, CancellationToken cancellationToken);
    Task<Result<BookingDto>> CheckOutAsync(Guid bookingId, CancellationToken cancellationToken);
    Task<Result<BookingDto>> MarkNoShowAsync(Guid bookingId, CancellationToken cancellationToken);
    Task<Result<BookingDto>> CancelBookingAsync(Guid bookingId, CancelBookingRequest request, CancellationToken cancellationToken);
}
