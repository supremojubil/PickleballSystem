using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Branches;
using PickleballSystem.Application.Common;
using PickleballSystem.Domain.Entities;
using PickleballSystem.Infrastructure.Persistence;

namespace PickleballSystem.Infrastructure.Services;

/// <summary>
/// Every query here is automatically limited to the caller's organization by the
/// DbContext query filter, so a branch of another organization simply "does not exist".
/// </summary>
public class BranchService : IBranchService
{
    private const string DefaultTimeZoneId = "Asia/Manila";

    private readonly AppDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<BranchService> _logger;

    public BranchService(
        AppDbContext dbContext,
        ITenantContext tenantContext,
        ILogger<BranchService> logger)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    public async Task<IReadOnlyList<BranchDto>> GetBranchesAsync(
        bool includeInactive,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.Branches.AsNoTracking();

        if (!includeInactive)
        {
            query = query.Where(branch => branch.IsActive);
        }

        var branches = await query
            .OrderBy(branch => branch.Name)
            .ToListAsync(cancellationToken);

        return branches.Select(ToDto).ToList();
    }

    public async Task<Result<BranchDto>> GetBranchAsync(
        Guid branchId,
        CancellationToken cancellationToken)
    {
        var branch = await _dbContext.Branches
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == branchId, cancellationToken);

        if (branch is null)
        {
            return Result<BranchDto>.NotFound("Branch not found.");
        }

        return Result<BranchDto>.Ok(ToDto(branch));
    }

    public async Task<Result<BranchDto>> CreateBranchAsync(
        CreateBranchRequest request,
        CancellationToken cancellationToken)
    {
        var organizationId = _tenantContext.OrganizationId;
        if (organizationId is null)
        {
            return Result<BranchDto>.Invalid(
                "Branches can only be created by a user that belongs to an organization.");
        }

        var timeZoneId = string.IsNullOrWhiteSpace(request.TimeZoneId)
            ? DefaultTimeZoneId
            : request.TimeZoneId.Trim();

        if (!IsValidTimeZone(timeZoneId))
        {
            return Result<BranchDto>.Invalid($"Unknown time zone '{timeZoneId}'.");
        }

        var code = request.Code.Trim().ToUpperInvariant();

        var codeExists = await _dbContext.Branches
            .AnyAsync(branch => branch.Code == code, cancellationToken);

        if (codeExists)
        {
            return Result<BranchDto>.Conflict($"A branch with code '{code}' already exists.");
        }

        var newBranch = new Branch
        {
            OrganizationId = organizationId.Value,
            Name = request.Name.Trim(),
            Code = code,
            Address = Clean(request.Address),
            ContactPhone = Clean(request.ContactPhone),
            TimeZoneId = timeZoneId,
            IsActive = true
        };

        _dbContext.Branches.Add(newBranch);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            // Two requests creating the same code at the same moment: the unique index wins.
            _logger.LogWarning(exception, "Could not save branch {Code}.", code);
            return Result<BranchDto>.Conflict($"A branch with code '{code}' already exists.");
        }

        return Result<BranchDto>.Ok(ToDto(newBranch));
    }

    public async Task<Result<BranchDto>> UpdateBranchAsync(
        Guid branchId,
        UpdateBranchRequest request,
        CancellationToken cancellationToken)
    {
        var branch = await _dbContext.Branches
            .FirstOrDefaultAsync(item => item.Id == branchId, cancellationToken);

        if (branch is null)
        {
            return Result<BranchDto>.NotFound("Branch not found.");
        }

        var timeZoneId = request.TimeZoneId.Trim();
        if (!IsValidTimeZone(timeZoneId))
        {
            return Result<BranchDto>.Invalid($"Unknown time zone '{timeZoneId}'.");
        }

        var code = request.Code.Trim().ToUpperInvariant();

        var codeExists = await _dbContext.Branches
            .AnyAsync(item => item.Code == code && item.Id != branchId, cancellationToken);

        if (codeExists)
        {
            return Result<BranchDto>.Conflict($"A branch with code '{code}' already exists.");
        }

        branch.Name = request.Name.Trim();
        branch.Code = code;
        branch.Address = Clean(request.Address);
        branch.ContactPhone = Clean(request.ContactPhone);
        branch.TimeZoneId = timeZoneId;
        branch.IsActive = request.IsActive;

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            _logger.LogWarning(exception, "Could not update branch {BranchId}.", branchId);
            return Result<BranchDto>.Conflict($"A branch with code '{code}' already exists.");
        }

        return Result<BranchDto>.Ok(ToDto(branch));
    }

    public async Task<Result<List<OperatingHoursDto>>> GetOperatingHoursAsync(
        Guid branchId,
        CancellationToken cancellationToken)
    {
        var branchExists = await _dbContext.Branches
            .AnyAsync(branch => branch.Id == branchId, cancellationToken);

        if (!branchExists)
        {
            return Result<List<OperatingHoursDto>>.NotFound("Branch not found.");
        }

        var rows = await _dbContext.OperatingHours
            .AsNoTracking()
            .Where(hours => hours.BranchId == branchId)
            .ToListAsync(cancellationToken);

        return Result<List<OperatingHoursDto>>.Ok(ToOrderedDtos(rows));
    }

    public async Task<Result<List<OperatingHoursDto>>> UpdateOperatingHoursAsync(
        Guid branchId,
        UpdateOperatingHoursRequest request,
        CancellationToken cancellationToken)
    {
        var branch = await _dbContext.Branches
            .FirstOrDefaultAsync(item => item.Id == branchId, cancellationToken);

        if (branch is null)
        {
            return Result<List<OperatingHoursDto>>.NotFound("Branch not found.");
        }

        var errors = ValidateOperatingHours(request.Days);
        if (errors.Count > 0)
        {
            return Result<List<OperatingHoursDto>>.Invalid(errors.ToArray());
        }

        var existingRows = await _dbContext.OperatingHours
            .Where(hours => hours.BranchId == branchId)
            .ToListAsync(cancellationToken);

        foreach (var day in request.Days)
        {
            var row = existingRows.FirstOrDefault(item => item.DayOfWeek == day.DayOfWeek);

            if (row is null)
            {
                row = new BranchOperatingHours
                {
                    OrganizationId = branch.OrganizationId,
                    BranchId = branch.Id,
                    DayOfWeek = day.DayOfWeek
                };

                _dbContext.OperatingHours.Add(row);
                existingRows.Add(row);
            }

            row.IsClosed = day.IsClosed;
            row.OpenTime = day.IsClosed ? null : day.OpenTime;
            row.CloseTime = day.IsClosed ? null : day.CloseTime;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result<List<OperatingHoursDto>>.Ok(ToOrderedDtos(existingRows));
    }

    private static List<string> ValidateOperatingHours(List<OperatingHoursDto> days)
    {
        var errors = new List<string>();

        var distinctDays = days.Select(day => day.DayOfWeek).Distinct().Count();
        if (days.Count != 7 || distinctDays != 7)
        {
            errors.Add("Provide exactly one entry for each of the 7 days of the week.");
        }

        foreach (var day in days)
        {
            if (day.IsClosed)
            {
                continue;
            }

            if (day.OpenTime is null || day.CloseTime is null)
            {
                errors.Add($"{day.DayOfWeek}: open and close times are required unless the day is closed.");
            }
            else if (day.OpenTime.Value >= day.CloseTime.Value)
            {
                // Overnight hours are not supported yet. For a branch that closes at
                // midnight, use 23:59:00 as the close time.
                errors.Add($"{day.DayOfWeek}: open time must be earlier than close time.");
            }
        }

        return errors;
    }

    private static List<OperatingHoursDto> ToOrderedDtos(IEnumerable<BranchOperatingHours> rows)
    {
        // Monday first, Sunday last.
        return rows
            .OrderBy(row => ((int)row.DayOfWeek + 6) % 7)
            .Select(row => new OperatingHoursDto
            {
                DayOfWeek = row.DayOfWeek,
                IsClosed = row.IsClosed,
                OpenTime = row.OpenTime,
                CloseTime = row.CloseTime
            })
            .ToList();
    }

    private static BranchDto ToDto(Branch branch)
    {
        return new BranchDto
        {
            Id = branch.Id,
            Name = branch.Name,
            Code = branch.Code,
            Address = branch.Address,
            ContactPhone = branch.ContactPhone,
            TimeZoneId = branch.TimeZoneId,
            IsActive = branch.IsActive
        };
    }

    private static string? Clean(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static bool IsValidTimeZone(string timeZoneId)
    {
        try
        {
            TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            return true;
        }
        catch (TimeZoneNotFoundException)
        {
            return false;
        }
        catch (InvalidTimeZoneException)
        {
            return false;
        }
    }
}
