using PickleballSystem.Application.Availability;
using PickleballSystem.Application.Common;

namespace PickleballSystem.Application.Abstractions;

public interface IAvailabilityService {
    /// <summary>The 30-minute slot calendar of every court of a branch for one local date.</summary>
    Task<Result<AvailabilityDto>> GetAvailabilityAsync(Guid branchId, DateOnly date, CancellationToken cancellationToken);
}
