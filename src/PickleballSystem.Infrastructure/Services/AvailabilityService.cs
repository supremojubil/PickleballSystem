using Microsoft.EntityFrameworkCore;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Availability;
using PickleballSystem.Application.Common;
using PickleballSystem.Domain.Common;
using PickleballSystem.Domain.Enums;
using PickleballSystem.Infrastructure.Persistence;

namespace PickleballSystem.Infrastructure.Services;

public class AvailabilityService : IAvailabilityService {
    private readonly AppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public AvailabilityService(AppDbContext dbContext, TimeProvider timeProvider) {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<Result<AvailabilityDto>> GetAvailabilityAsync(Guid branchId, DateOnly date, CancellationToken cancellationToken) {
        var branch = await _dbContext.Branches.AsNoTracking().FirstOrDefaultAsync(item => item.Id == branchId, cancellationToken);
        if (branch is null) {
            return Result<AvailabilityDto>.NotFound("Branch not found.");
        }
        var timeZone = BranchTime.FindTimeZone(branch.TimeZoneId);
        if (timeZone is null) {
            return Result<AvailabilityDto>.Invalid($"The branch time zone '{branch.TimeZoneId}' is not recognized.");
        }
        var hours = await _dbContext.OperatingHours.AsNoTracking().FirstOrDefaultAsync(item => item.BranchId == branchId && item.DayOfWeek == date.DayOfWeek, cancellationToken);
        var courts = await _dbContext.Courts
            .AsNoTracking()
            .Where(court => court.BranchId == branchId)
            .OrderBy(court => court.Name)
            .ToListAsync(cancellationToken);

        var result = new AvailabilityDto {
            BranchId = branchId,
            Date = date,
            TimeZoneId = branch.TimeZoneId
        };

        var isOpen = hours is not null
            && !hours.IsClosed
            && hours.OpenTime.HasValue
            && hours.CloseTime.HasValue;

        result.IsClosed = !isOpen;

        if (!isOpen) {
            result.Courts = courts
                .Select(court => new CourtAvailabilityDto {
                    CourtId = court.Id,
                    CourtName = court.Name,
                    CourtStatus = court.Status
                })
                .ToList();

            return Result<AvailabilityDto>.Ok(result);
        }

        var openTime = hours!.OpenTime!.Value;
        var closeTime = hours.CloseTime!.Value;

        result.OpenTime = openTime;
        result.CloseTime = closeTime;

        var openMinutes = RateSchedule.StartMinutes(openTime);
        var closeMinutes = BranchTime.ClosingMinutes(closeTime);

        var dayStartLocal = date.ToDateTime(TimeOnly.MinValue);
        var rangeStartUtc = BranchTime.ToUtc(dayStartLocal.AddMinutes(openMinutes), timeZone);
        var rangeEndUtc = BranchTime.ToUtc(dayStartLocal.AddMinutes(closeMinutes), timeZone);

        var courtIds = courts.Select(court => court.Id).ToList();

        var bookedSlots = await _dbContext.BookingSlots
            .AsNoTracking()
            .Where(slot => courtIds.Contains(slot.CourtId)
                && slot.SlotStartUtc >= rangeStartUtc
                && slot.SlotStartUtc < rangeEndUtc)
            .Select(slot => new { slot.CourtId, slot.SlotStartUtc, slot.BookingId })
            .ToListAsync(cancellationToken);

        var bookedLookup = bookedSlots.ToDictionary(
            slot => (slot.CourtId, slot.SlotStartUtc),
            slot => slot.BookingId);

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        foreach (var court in courts) {
            var courtDto = new CourtAvailabilityDto {
                CourtId = court.Id,
                CourtName = court.Name,
                CourtStatus = court.Status
            };

            for (var minute = openMinutes; minute < closeMinutes; minute += RateSchedule.SliceMinutes) {
                var slotStartLocal = dayStartLocal.AddMinutes(minute);

                // Skip a local time that does not exist (daylight-saving gap).
                if (timeZone.IsInvalidTime(slotStartLocal)) {
                    continue;
                }

                var slotEndLocal = slotStartLocal.AddMinutes(RateSchedule.SliceMinutes);
                var slotStartUtc = BranchTime.ToUtc(slotStartLocal, timeZone);
                var slotEndUtc = slotStartUtc.AddMinutes(RateSchedule.SliceMinutes);

                var slot = new AvailabilitySlotDto {
                    StartTime = slotStartLocal,
                    EndTime = slotEndLocal
                };

                if (court.Status != CourtStatus.Available) {
                    slot.Status = AvailabilitySlotStatus.Unavailable;
                }
                else if (bookedLookup.TryGetValue((court.Id, slotStartUtc), out var bookingId)) {
                    slot.Status = AvailabilitySlotStatus.Booked;
                    slot.BookingId = bookingId;
                }
                else if (slotEndUtc <= nowUtc) {
                    slot.Status = AvailabilitySlotStatus.Unavailable;
                }
                else {
                    slot.Status = AvailabilitySlotStatus.Available;
                }

                courtDto.Slots.Add(slot);
            }

            result.Courts.Add(courtDto);
        }

        return Result<AvailabilityDto>.Ok(result);
    }
}
