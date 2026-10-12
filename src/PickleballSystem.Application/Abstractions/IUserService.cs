using PickleballSystem.Application.Common;
using PickleballSystem.Application.Users;

namespace PickleballSystem.Application.Abstractions;

public interface IUserService {
    Task<Result<PagedResult<StaffUserDto>>> SearchAsync(StaffSearchRequest request, CancellationToken cancellationToken);

    Task<Result<StaffUserDto>> GetAsync(Guid userId, CancellationToken cancellationToken);

    Task<Result<StaffUserDto>> CreateAsync(CreateStaffRequest request, CancellationToken cancellationToken);

    Task<Result<StaffUserDto>> UpdateAsync(Guid userId, UpdateStaffRequest request, CancellationToken cancellationToken);

    Task<Result<StaffUserDto>> SetRoleAsync(Guid userId, SetStaffRoleRequest request, CancellationToken cancellationToken);

    Task<Result<StaffUserDto>> SetBranchesAsync(Guid userId, SetStaffBranchesRequest request, CancellationToken cancellationToken);

    Task<Result<bool>> ResetPasswordAsync(Guid userId, ResetStaffPasswordRequest request, CancellationToken cancellationToken);

    Task<Result<StaffUserDto>> UnlockAsync(Guid userId, CancellationToken cancellationToken);

    Task<Result<bool>> ChangeOwnPasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken);

    Task<List<RoleDto>> GetRolesAsync(CancellationToken cancellationToken);
}
