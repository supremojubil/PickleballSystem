using Microsoft.AspNetCore.Mvc;
using PickleballSystem.Api.Authorization;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Bookings;
using PickleballSystem.Application.Common;
using PickleballSystem.Domain.Constants;

namespace PickleballSystem.Api.Controllers;

[Route("api/bookings")]
public class BookingsController : ApiControllerBase {
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService) {
        _bookingService = bookingService;
    }

    /// <summary>Lists bookings with filters and paging. "date" needs "branchId".</summary>
    [HttpGet]
    [HasPermission(Permissions.Booking.View)]
    public async Task<ActionResult<PagedResult<BookingSummaryDto>>> SearchBookings([FromQuery] BookingSearchRequest request, CancellationToken cancellationToken) {
        var result = await _bookingService.SearchAsync(request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.Booking.View)]
    public async Task<ActionResult<BookingDto>> GetBooking(Guid id, CancellationToken cancellationToken) {
        var result = await _bookingService.GetBookingAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Creates a confirmed booking. Returns 409 if the court is already taken.</summary>
    [HttpPost]
    [HasPermission(Permissions.Booking.Create)]
    public async Task<ActionResult<BookingDto>> CreateBooking(CreateBookingRequest request, CancellationToken cancellationToken) {
        var result = await _bookingService.CreateBookingAsync(request, cancellationToken);
        if (!result.Succeeded) {
            return ToErrorResponse(result);
        }
        return CreatedAtAction(nameof(GetBooking), new { id = result.Value!.Id }, result.Value);
    }

    /// <summary>Edits the notes of a booking that is not completed, cancelled or no-show.</summary>
    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.Booking.Edit)]
    public async Task<ActionResult<BookingDto>> UpdateBooking(Guid id, UpdateBookingRequest request, CancellationToken cancellationToken) {
        var result = await _bookingService.UpdateBookingAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }

    /// <summary>Moves a booking to another time and/or court of the same branch (re-priced).</summary>
    [HttpPost("{id:guid}/reschedule")]
    [HasPermission(Permissions.Booking.Edit)]
    public async Task<ActionResult<BookingDto>> RescheduleBooking(Guid id, RescheduleBookingRequest request, CancellationToken cancellationToken) {
        var result = await _bookingService.RescheduleBookingAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("{id:guid}/confirm")]
    [HasPermission(Permissions.Booking.Edit)]
    public async Task<ActionResult<BookingDto>> ConfirmBooking(Guid id, CancellationToken cancellationToken) {
        var result = await _bookingService.ConfirmBookingAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("{id:guid}/check-in")]
    [HasPermission(Permissions.Booking.Edit)]
    public async Task<ActionResult<BookingDto>> CheckIn(Guid id, CancellationToken cancellationToken) {
        var result = await _bookingService.CheckInAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("{id:guid}/check-out")]
    [HasPermission(Permissions.Booking.Edit)]
    public async Task<ActionResult<BookingDto>> CheckOut(Guid id, CancellationToken cancellationToken) {
        var result = await _bookingService.CheckOutAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("{id:guid}/no-show")]
    [HasPermission(Permissions.Booking.Edit)]
    public async Task<ActionResult<BookingDto>> MarkNoShow(Guid id, CancellationToken cancellationToken) {
        var result = await _bookingService.MarkNoShowAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("{id:guid}/cancel")]
    [HasPermission(Permissions.Booking.Cancel)]
    public async Task<ActionResult<BookingDto>> CancelBooking(Guid id, CancelBookingRequest request, CancellationToken cancellationToken) {
        var result = await _bookingService.CancelBookingAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }
}
