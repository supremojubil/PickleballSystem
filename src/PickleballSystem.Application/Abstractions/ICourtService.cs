using PickleballSystem.Application.Common;
using PickleballSystem.Application.Courts;
using PickleballSystem.Domain.Enums;

namespace PickleballSystem.Application.Abstractions;

public interface ICourtService
{
    Task<IReadOnlyList<CourtDto>> GetCourtsAsync(
        Guid? branchId,
        CourtStatus? status,
        CancellationToken cancellationToken);

    Task<Result<CourtDto>> GetCourtAsync(
        Guid courtId,
        CancellationToken cancellationToken);

    Task<Result<CourtDto>> CreateCourtAsync(
        CreateCourtRequest request,
        CancellationToken cancellationToken);

    Task<Result<CourtDto>> UpdateCourtAsync(
        Guid courtId,
        UpdateCourtRequest request,
        CancellationToken cancellationToken);
}
