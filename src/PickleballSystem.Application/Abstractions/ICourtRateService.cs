using PickleballSystem.Application.Common;
using PickleballSystem.Application.CourtRates;

namespace PickleballSystem.Application.Abstractions;

public interface ICourtRateService {
    Task<IReadOnlyList<CourtRateDto>> GetRatesAsync(Guid? branchId, Guid? courtId, bool includeInactive, CancellationToken cancellationToken);
    Task<Result<CourtRateDto>> GetRateAsync(Guid rateId, CancellationToken cancellationToken);
    Task<Result<CourtRateDto>> CreateRateAsync(CreateCourtRateRequest request, CancellationToken cancellationToken);
    Task<Result<CourtRateDto>> UpdateRateAsync(Guid rateId, UpdateCourtRateRequest request, CancellationToken cancellationToken);
}
