using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Audit;
using PickleballSystem.Application.Common;
using PickleballSystem.Application.Users;
using PickleballSystem.Domain.Constants;
using PickleballSystem.Domain.Entities;
using PickleballSystem.Infrastructure.Identity;
using PickleballSystem.Infrastructure.Persistence;

namespace PickleballSystem.Infrastructure.Services;

/// <summary>
/// Staff management for the caller's own organization.
///
/// IMPORTANT: the Identity Users table is NOT covered by the tenant query filter (login must
/// find users across organizations), so EVERY query here filters on the caller's
/// OrganizationId explicitly. A user of another organization simply "does not exist".
/// </summary>
public class UserService : IUserService {
    private const string NoOrganizationMessage = "This action is only available to users that belong to an organization.";

    private const string LastOwnerMessage = "An organization must keep at least one active owner.";

    private const int MaxSearchTerms = 5;

    private readonly AppDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<UserService> _logger;
    private readonly IAuditService _auditService;

    public UserService(AppDbContext dbContext, UserManager<ApplicationUser> userManager, ITenantContext tenantContext, ICurrentUser currentUser, ILogger<UserService> logger, IAuditService auditService) {
        _dbContext = dbContext;
        _userManager = userManager;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _logger = logger;
        _auditService = auditService;
    }

    // ------------------------------------------------------------------ queries

    public async Task<Result<PagedResult<StaffUserDto>>> SearchAsync(StaffSearchRequest request, CancellationToken cancellationToken) {
        var organizationId = _tenantContext.OrganizationId;
        if (organizationId is null) {
            return Result<PagedResult<StaffUserDto>>.Invalid(NoOrganizationMessage);
        }

        IQueryable<ApplicationUser> query = OrganizationStaff(organizationId.Value).AsNoTracking();

        if (request.IsActive.HasValue) {
            var isActive = request.IsActive.Value;
            query = query.Where(user => user.IsActive == isActive);
        }

        if (!string.IsNullOrWhiteSpace(request.Role)) {
            var role = StaffRoles.Find(request.Role);
            if (role is null) {
                return Result<PagedResult<StaffUserDto>>.Invalid(UnknownRoleMessage());
            }

            query = query.Where(user => _dbContext.UserRoles.Any(userRole =>
                userRole.UserId == user.Id
                && _dbContext.Roles.Any(item => item.Id == userRole.RoleId && item.Name == role)));
        }

        if (!string.IsNullOrWhiteSpace(request.Search)) {
            var terms = request.Search
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Take(MaxSearchTerms);

            foreach (var term in terms) {
                var currentTerm = term;

                query = query.Where(user => user.FullName.Contains(currentTerm)
                    || (user.Email != null && user.Email.Contains(currentTerm))
                    || (user.PhoneNumber != null && user.PhoneNumber.Contains(currentTerm)));
            }
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var users = await query
            .OrderBy(user => user.FullName)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var page = new PagedResult<StaffUserDto> {
            Items = await MapAsync(users, cancellationToken),
            Page = request.Page,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };

        return Result<PagedResult<StaffUserDto>>.Ok(page);
    }

    public async Task<Result<StaffUserDto>> GetAsync(Guid userId, CancellationToken cancellationToken) {
        var organizationId = _tenantContext.OrganizationId;
        if (organizationId is null) {
            return Result<StaffUserDto>.Invalid(NoOrganizationMessage);
        }

        var user = await OrganizationStaff(organizationId.Value)
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == userId, cancellationToken);

        if (user is null) {
            return Result<StaffUserDto>.NotFound("User not found.");
        }

        var mapped = await MapAsync(new List<ApplicationUser> { user }, cancellationToken);
        return Result<StaffUserDto>.Ok(mapped[0]);
    }

    public async Task<List<RoleDto>> GetRolesAsync(CancellationToken cancellationToken) {
        var roleNames = StaffRoles.Assignable.ToList();

        var rows = await (
            from role in _dbContext.Roles
            join claim in _dbContext.RoleClaims on role.Id equals claim.RoleId
            where roleNames.Contains(role.Name!) && claim.ClaimType == AppClaimTypes.Permission
            select new { RoleName = role.Name, Permission = claim.ClaimValue })
            .ToListAsync(cancellationToken);

        return roleNames
            .Select(name => new RoleDto {
                Name = name,
                Permissions = rows
                    .Where(row => row.RoleName == name)
                    .Select(row => row.Permission!)
                    .OrderBy(permission => permission)
                    .ToList()
            })
            .ToList();
    }

    // ------------------------------------------------------------------ create / update

    public async Task<Result<StaffUserDto>> CreateAsync(CreateStaffRequest request, CancellationToken cancellationToken) {
        var organizationId = _tenantContext.OrganizationId;
        if (organizationId is null) {
            return Result<StaffUserDto>.Invalid(NoOrganizationMessage);
        }

        var role = StaffRoles.Find(request.Role);
        if (role is null) {
            return Result<StaffUserDto>.Invalid(UnknownRoleMessage());
        }

        if (role == Roles.OrganizationOwner && !await CallerIsOwnerAsync(cancellationToken)) {
            return Result<StaffUserDto>.Forbidden("Only an organization owner can create another owner.");
        }

        var email = request.Email.Trim();

        if (await _userManager.FindByEmailAsync(email) is not null) {
            return Result<StaffUserDto>.Conflict("A user with this email already exists.");
        }

        var branchIds = request.BranchIds.Distinct().ToList();
        var branchError = await CheckBranchesExistAsync(branchIds, cancellationToken);
        if (branchError is not null) {
            return Result<StaffUserDto>.NotFound(branchError);
        }

        // User, role and branch assignments must all succeed or none of them.
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var user = new ApplicationUser {
            UserName = email,
            Email = email,
            PhoneNumber = Clean(request.PhoneNumber),
            FullName = request.FullName.Trim(),
            OrganizationId = organizationId.Value,
            IsActive = true
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded) {
            await transaction.RollbackAsync(cancellationToken);
            return Result<StaffUserDto>.Invalid(DescribeErrors(createResult));
        }

        var roleResult = await _userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded) {
            await transaction.RollbackAsync(cancellationToken);
            return Result<StaffUserDto>.Invalid(DescribeErrors(roleResult));
        }

        foreach (var branchId in branchIds) {
            _dbContext.StaffBranchAssignments.Add(new StaffBranchAssignment {
                OrganizationId = organizationId.Value,
                UserId = user.Id,
                BranchId = branchId
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation("Staff member {UserId} created with role {Role}.", user.Id, role);

        return await GetAsync(user.Id, cancellationToken);
    }

    public async Task<Result<StaffUserDto>> UpdateAsync(Guid userId, UpdateStaffRequest request, CancellationToken cancellationToken) {
        var organizationId = _tenantContext.OrganizationId;
        if (organizationId is null) {
            return Result<StaffUserDto>.Invalid(NoOrganizationMessage);
        }

        var user = await FindTrackedAsync(organizationId.Value, userId, cancellationToken);
        if (user is null) {
            return Result<StaffUserDto>.NotFound("User not found.");
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        var targetIsOwner = currentRoles.Contains(Roles.OrganizationOwner);

        if (targetIsOwner && !await CallerIsOwnerAsync(cancellationToken)) {
            return Result<StaffUserDto>.Forbidden("Only an organization owner can change an owner account.");
        }

        var isDeactivating = user.IsActive && !request.IsActive;

        if (isDeactivating) {
            if (user.Id == _currentUser.UserId) {
                return Result<StaffUserDto>.Invalid("You cannot deactivate your own account.");
            }

            if (targetIsOwner && !await HasAnotherActiveOwnerAsync(organizationId.Value, user.Id, cancellationToken)) {
                return Result<StaffUserDto>.Invalid(LastOwnerMessage);
            }
        }

        var activeChanged = user.IsActive != request.IsActive;

        user.FullName = request.FullName.Trim();
        user.PhoneNumber = Clean(request.PhoneNumber);
        user.IsActive = request.IsActive;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded) {
            return Result<StaffUserDto>.Invalid(DescribeErrors(updateResult));
        }

        if (activeChanged) {
            // Invalidates every token this user already holds, so a deactivation takes
            // effect immediately instead of when the token expires.
            await _userManager.UpdateSecurityStampAsync(user);
        }

        return await GetAsync(user.Id, cancellationToken);
    }

    public async Task<Result<StaffUserDto>> SetRoleAsync(Guid userId, SetStaffRoleRequest request, CancellationToken cancellationToken) {
        var organizationId = _tenantContext.OrganizationId;
        if (organizationId is null) {
            return Result<StaffUserDto>.Invalid(NoOrganizationMessage);
        }

        var newRole = StaffRoles.Find(request.Role);
        if (newRole is null) {
            return Result<StaffUserDto>.Invalid(UnknownRoleMessage());
        }

        var user = await FindTrackedAsync(organizationId.Value, userId, cancellationToken);
        if (user is null) {
            return Result<StaffUserDto>.NotFound("User not found.");
        }

        if (user.Id == _currentUser.UserId) {
            return Result<StaffUserDto>.Invalid("You cannot change your own role.");
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        var targetIsOwner = currentRoles.Contains(Roles.OrganizationOwner);

        if ((targetIsOwner || newRole == Roles.OrganizationOwner) && !await CallerIsOwnerAsync(cancellationToken)) {
            return Result<StaffUserDto>.Forbidden("Only an organization owner can grant or remove the owner role.");
        }

        if (targetIsOwner
            && newRole != Roles.OrganizationOwner
            && !await HasAnotherActiveOwnerAsync(organizationId.Value, user.Id, cancellationToken)) {
            return Result<StaffUserDto>.Invalid(LastOwnerMessage);
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        if (currentRoles.Count > 0) {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removeResult.Succeeded) {
                await transaction.RollbackAsync(cancellationToken);
                return Result<StaffUserDto>.Invalid(DescribeErrors(removeResult));
            }
        }

        var addResult = await _userManager.AddToRoleAsync(user, newRole);
        if (!addResult.Succeeded) {
            await transaction.RollbackAsync(cancellationToken);
            return Result<StaffUserDto>.Invalid(DescribeErrors(addResult));
        }

        // Old tokens carry the old permissions, so they are invalidated right away.
        await _userManager.UpdateSecurityStampAsync(user);

        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation("Role of user {UserId} changed to {Role}.", user.Id, newRole);

        return await GetAsync(user.Id, cancellationToken);
    }

    public async Task<Result<StaffUserDto>> SetBranchesAsync(Guid userId, SetStaffBranchesRequest request, CancellationToken cancellationToken) {
        var organizationId = _tenantContext.OrganizationId;
        if (organizationId is null) {
            return Result<StaffUserDto>.Invalid(NoOrganizationMessage);
        }

        var user = await FindTrackedAsync(organizationId.Value, userId, cancellationToken);
        if (user is null) {
            return Result<StaffUserDto>.NotFound("User not found.");
        }

        var wantedBranchIds = request.BranchIds.Distinct().ToList();
        var branchError = await CheckBranchesExistAsync(wantedBranchIds, cancellationToken);
        if (branchError is not null) {
            return Result<StaffUserDto>.NotFound(branchError);
        }

        var existing = await _dbContext.StaffBranchAssignments
            .Where(assignment => assignment.UserId == user.Id)
            .ToListAsync(cancellationToken);

        _dbContext.StaffBranchAssignments.RemoveRange(existing.Where(assignment => !wantedBranchIds.Contains(assignment.BranchId)));

        var existingBranchIds = existing.Select(assignment => assignment.BranchId).ToHashSet();

        foreach (var branchId in wantedBranchIds.Where(id => !existingBranchIds.Contains(id))) {
            _dbContext.StaffBranchAssignments.Add(new StaffBranchAssignment {
                OrganizationId = organizationId.Value,
                UserId = user.Id,
                BranchId = branchId
            });
        }

        try {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) {
            _logger.LogWarning(exception, "Could not update branch assignments of user {UserId}.", user.Id);
            return Result<StaffUserDto>.Conflict("The branch assignments changed at the same time. Please try again.");
        }

        return await GetAsync(user.Id, cancellationToken);
    }

    // ------------------------------------------------------------------ passwords / lockout

    public async Task<Result<bool>> ResetPasswordAsync(Guid userId, ResetStaffPasswordRequest request, CancellationToken cancellationToken) {
        var organizationId = _tenantContext.OrganizationId;
        if (organizationId is null) {
            return Result<bool>.Invalid(NoOrganizationMessage);
        }

        var user = await FindTrackedAsync(organizationId.Value, userId, cancellationToken);
        if (user is null) {
            return Result<bool>.NotFound("User not found.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        if (roles.Contains(Roles.OrganizationOwner)
            && user.Id != _currentUser.UserId
            && !await CallerIsOwnerAsync(cancellationToken)) {
            return Result<bool>.Forbidden("Only an organization owner can reset an owner's password.");
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, request.NewPassword);

        if (!result.Succeeded) {
            return Result<bool>.Invalid(DescribeErrors(result));
        }

        // A password reset also clears any lockout. ResetPasswordAsync already renewed the
        // security stamp, so the user's old tokens stop working.
        await _userManager.SetLockoutEndDateAsync(user, null);
        await _userManager.ResetAccessFailedCountAsync(user);

        _logger.LogInformation("Password of user {UserId} was reset by an administrator.", user.Id);

        await _auditService.LogEventAsync(
            new AuditEvent { Action = "User.PasswordReset", EntityType = "User", EntityId = user.Id.ToString() },
            cancellationToken);

        return Result<bool>.Ok(true);
    }

    public async Task<Result<StaffUserDto>> UnlockAsync(Guid userId, CancellationToken cancellationToken) {
        var organizationId = _tenantContext.OrganizationId;
        if (organizationId is null) {
            return Result<StaffUserDto>.Invalid(NoOrganizationMessage);
        }

        var user = await FindTrackedAsync(organizationId.Value, userId, cancellationToken);
        if (user is null) {
            return Result<StaffUserDto>.NotFound("User not found.");
        }

        await _userManager.SetLockoutEndDateAsync(user, null);
        await _userManager.ResetAccessFailedCountAsync(user);

        await _auditService.LogEventAsync(
            new AuditEvent { Action = "User.Unlocked", EntityType = "User", EntityId = user.Id.ToString() },
            cancellationToken);

        return await GetAsync(user.Id, cancellationToken);
    }

    public async Task<Result<bool>> ChangeOwnPasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken) {
        var userId = _currentUser.UserId;
        if (userId is null) {
            return Result<bool>.Unauthorized("You must be signed in to change your password.");
        }

        var user = await _userManager.FindByIdAsync(userId.Value.ToString());
        if (user is null) {
            return Result<bool>.Unauthorized("You must be signed in to change your password.");
        }

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);

        if (!result.Succeeded) {
            return Result<bool>.Invalid(DescribeErrors(result));
        }

        // ChangePasswordAsync renews the security stamp: the current token stops working
        // and the user signs in again with the new password.
        await _auditService.LogEventAsync(
            new AuditEvent { Action = "User.PasswordChanged", EntityType = "User", EntityId = user.Id.ToString() },
            cancellationToken);

        return Result<bool>.Ok(true);
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>The staff (non-customer) users of one organization.</summary>
    private IQueryable<ApplicationUser> OrganizationStaff(Guid organizationId) {
        return _dbContext.Users.Where(user => user.OrganizationId == organizationId
            && !_dbContext.UserRoles.Any(userRole => userRole.UserId == user.Id 
                && _dbContext.Roles.Any(role => role.Id == userRole.RoleId && role.Name == Roles.Customer)));
    }

    private Task<ApplicationUser?> FindTrackedAsync(Guid organizationId, Guid userId, CancellationToken cancellationToken) {
        return OrganizationStaff(organizationId).FirstOrDefaultAsync(user => user.Id == userId, cancellationToken);
    }

    private async Task<bool> CallerIsOwnerAsync(CancellationToken cancellationToken) {
        var callerId = _currentUser.UserId;
        if (callerId is null) {
            return false;
        }

        return await (
            from userRole in _dbContext.UserRoles
            join role in _dbContext.Roles on userRole.RoleId equals role.Id
            where userRole.UserId == callerId.Value && role.Name == Roles.OrganizationOwner
            select userRole.UserId)
            .AnyAsync(cancellationToken);
    }

    private async Task<bool> HasAnotherActiveOwnerAsync(Guid organizationId, Guid excludedUserId, CancellationToken cancellationToken) {
        return await (
            from user in _dbContext.Users
            join userRole in _dbContext.UserRoles on user.Id equals userRole.UserId
            join role in _dbContext.Roles on userRole.RoleId equals role.Id
            where user.OrganizationId == organizationId
                && user.IsActive
                && user.Id != excludedUserId
                && role.Name == Roles.OrganizationOwner
            select user.Id)
            .AnyAsync(cancellationToken);
    }

    /// <summary>Branches are tenant-filtered, so a branch of another organization counts as missing.</summary>
    private async Task<string?> CheckBranchesExistAsync(List<Guid> branchIds, CancellationToken cancellationToken) {
        if (branchIds.Count == 0) {
            return null;
        }

        var found = await _dbContext.Branches.Where(branch => branchIds.Contains(branch.Id)).CountAsync(cancellationToken);
        return found == branchIds.Count ? null : "One or more branches were not found.";
    }

    private async Task<List<StaffUserDto>> MapAsync(List<ApplicationUser> users, CancellationToken cancellationToken) {
        var userIds = users.Select(user => user.Id).ToList();

        var roleRows = await (
            from userRole in _dbContext.UserRoles
            join role in _dbContext.Roles on userRole.RoleId equals role.Id
            where userIds.Contains(userRole.UserId)
            select new { userRole.UserId, RoleName = role.Name })
            .ToListAsync(cancellationToken);

        var branchRows = await (
            from assignment in _dbContext.StaffBranchAssignments
            join branch in _dbContext.Branches on assignment.BranchId equals branch.Id
            where userIds.Contains(assignment.UserId)
            select new { assignment.UserId, BranchId = branch.Id, BranchName = branch.Name })
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;

        return users
            .Select(user => new StaffUserDto {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                FullName = user.FullName,
                PhoneNumber = user.PhoneNumber,
                Role = roleRows
                    .Where(row => row.UserId == user.Id)
                    .Select(row => row.RoleName)
                    .OrderBy(name => name)
                    .FirstOrDefault(),
                IsActive = user.IsActive,
                IsLockedOut = user.LockoutEnd.HasValue && user.LockoutEnd.Value > now,
                CreatedAtUtc = user.CreatedAtUtc,
                Branches = branchRows
                    .Where(row => row.UserId == user.Id)
                    .OrderBy(row => row.BranchName)
                    .Select(row => new StaffBranchDto { Id = row.BranchId, Name = row.BranchName })
                    .ToList()
            })
            .ToList();
    }

    private static string UnknownRoleMessage() {
        return "Role must be one of: " + string.Join(", ", StaffRoles.Assignable) + ".";
    }

    private static string[] DescribeErrors(IdentityResult result) {
        return result.Errors.Select(error => error.Description).ToArray();
    }

    private static string? Clean(string? value) {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
