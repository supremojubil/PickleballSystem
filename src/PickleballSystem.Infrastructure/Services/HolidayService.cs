using Microsoft.EntityFrameworkCore;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Common;
using PickleballSystem.Application.Holidays;
using PickleballSystem.Domain.Entities;
using PickleballSystem.Infrastructure.Persistence;

namespace PickleballSystem.Infrastructure.Services;

public class HolidayService : IHolidayService {
    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public HolidayService(AppDbContext dbContext, ITenantContext tenantContext) {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<Result<List<HolidayDto>>> GetHolidaysAsync(
        Guid? branchId,
        int? year,
        CancellationToken cancellationToken) {
        if (year.HasValue && (year.Value < 2000 || year.Value > 2100)) {
            return Result<List<HolidayDto>>.Invalid("Year must be between 2000 and 2100.");
        }

        IQueryable<Holiday> query = _dbContext.Holidays.AsNoTracking();

        if (branchId.HasValue) {
            query = query.Where(holiday => holiday.BranchId == null || holiday.BranchId == branchId.Value);
        }

        if (year.HasValue) {
            var firstDay = new DateOnly(year.Value, 1, 1);
            var lastDay = new DateOnly(year.Value, 12, 31);
            query = query.Where(holiday => holiday.Date >= firstDay && holiday.Date <= lastDay);
        }

        var holidays = await query
            .OrderBy(holiday => holiday.Date)
            .ThenBy(holiday => holiday.Name)
            .ToListAsync(cancellationToken);

        return Result<List<HolidayDto>>.Ok(holidays.Select(ToDto).ToList());
    }

    public async Task<Result<HolidayDto>> CreateHolidayAsync(
        CreateHolidayRequest request,
        CancellationToken cancellationToken) {
        Guid organizationId;

        if (request.BranchId.HasValue) {
            var branch = await _dbContext.Branches
                .FirstOrDefaultAsync(item => item.Id == request.BranchId.Value, cancellationToken);

            if (branch is null) {
                return Result<HolidayDto>.NotFound("Branch not found.");
            }

            organizationId = branch.OrganizationId;
        }
        else {
            if (_tenantContext.OrganizationId is null) {
                return Result<HolidayDto>.Invalid(
                    "Organization-wide holidays can only be created by a user that belongs to an organization.");
            }

            organizationId = _tenantContext.OrganizationId.Value;
        }

        var date = request.Date!.Value;

        var alreadyExists = await _dbContext.Holidays
            .AnyAsync(
                holiday => holiday.Date == date && holiday.BranchId == request.BranchId,
                cancellationToken);

        if (alreadyExists) {
            return Result<HolidayDto>.Conflict($"A holiday on {date:yyyy-MM-dd} already exists for this scope.");
        }

        var newHoliday = new Holiday {
            OrganizationId = organizationId,
            BranchId = request.BranchId,
            Date = date,
            Name = request.Name.Trim()
        };

        _dbContext.Holidays.Add(newHoliday);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result<HolidayDto>.Ok(ToDto(newHoliday));
    }

    public async Task<Result<bool>> DeleteHolidayAsync(
        Guid holidayId,
        CancellationToken cancellationToken) {
        var holiday = await _dbContext.Holidays
            .FirstOrDefaultAsync(item => item.Id == holidayId, cancellationToken);

        if (holiday is null) {
            return Result<bool>.NotFound("Holiday not found.");
        }

        // Holidays are configuration data, so a hard delete is fine. Prices that were
        // already charged are stored on the booking and are not affected.
        _dbContext.Holidays.Remove(holiday);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result<bool>.Ok(true);
    }

    private static HolidayDto ToDto(Holiday holiday) {
        return new HolidayDto {
            Id = holiday.Id,
            BranchId = holiday.BranchId,
            Name = holiday.Name,
            Date = holiday.Date
        };
    }
}
