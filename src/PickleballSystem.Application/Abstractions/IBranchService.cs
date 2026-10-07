using PickleballSystem.Application.Branches;
using PickleballSystem.Application.Common;

namespace PickleballSystem.Application.Abstractions;

public interface IBranchService
{
    Task<IReadOnlyList<BranchDto>> GetBranchesAsync(
        bool includeInactive,
        CancellationToken cancellationToken);

    Task<Result<BranchDto>> GetBranchAsync(
        Guid branchId,
        CancellationToken cancellationToken);

    Task<Result<BranchDto>> CreateBranchAsync(
        CreateBranchRequest request,
        CancellationToken cancellationToken);

    Task<Result<BranchDto>> UpdateBranchAsync(
        Guid branchId,
        UpdateBranchRequest request,
        CancellationToken cancellationToken);

    Task<Result<List<OperatingHoursDto>>> GetOperatingHoursAsync(
        Guid branchId,
        CancellationToken cancellationToken);

    Task<Result<List<OperatingHoursDto>>> UpdateOperatingHoursAsync(
        Guid branchId,
        UpdateOperatingHoursRequest request,
        CancellationToken cancellationToken);
}
