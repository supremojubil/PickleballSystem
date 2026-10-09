using PickleballSystem.Application.Common;
using PickleballSystem.Application.Holidays;

namespace PickleballSystem.Application.Abstractions;

public interface IHolidayService {
    /// <summary>
    /// When branchId is given, returns the holidays that apply to that branch
    /// (its own plus the organization-wide ones).
    /// </summary>
    Task<Result<List<HolidayDto>>> GetHolidaysAsync(Guid? branchId, int? year, CancellationToken cancellationToken);
    Task<Result<HolidayDto>> CreateHolidayAsync(CreateHolidayRequest request, CancellationToken cancellationToken);
    Task<Result<bool>> DeleteHolidayAsync(Guid holidayId, CancellationToken cancellationToken);
}
