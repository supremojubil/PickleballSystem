using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Common;
using PickleballSystem.Application.Courts;
using PickleballSystem.Domain.Entities;
using PickleballSystem.Domain.Enums;
using PickleballSystem.Infrastructure.Persistence;

namespace PickleballSystem.Infrastructure.Services;

public class CourtService : ICourtService
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<CourtService> _logger;

    public CourtService(AppDbContext dbContext, ILogger<CourtService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<IReadOnlyList<CourtDto>> GetCourtsAsync(
        Guid? branchId,
        CourtStatus? status,
        CancellationToken cancellationToken)
    {
        IQueryable<Court> query = _dbContext.Courts
            .AsNoTracking()
            .Include(court => court.Branch);

        if (branchId.HasValue)
        {
            query = query.Where(court => court.BranchId == branchId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(court => court.Status == status.Value);
        }

        var courts = await query
            .OrderBy(court => court.Branch.Name)
            .ThenBy(court => court.Name)
            .ToListAsync(cancellationToken);

        return courts.Select(court => ToDto(court, court.Branch.Name)).ToList();
    }

    public async Task<Result<CourtDto>> GetCourtAsync(
        Guid courtId,
        CancellationToken cancellationToken)
    {
        var court = await _dbContext.Courts
            .AsNoTracking()
            .Include(item => item.Branch)
            .FirstOrDefaultAsync(item => item.Id == courtId, cancellationToken);

        if (court is null)
        {
            return Result<CourtDto>.NotFound("Court not found.");
        }

        return Result<CourtDto>.Ok(ToDto(court, court.Branch.Name));
    }

    public async Task<Result<CourtDto>> CreateCourtAsync(
        CreateCourtRequest request,
        CancellationToken cancellationToken)
    {
        // The tenant query filter hides branches of other organizations, so a branch
        // id that belongs to someone else is reported as "not found".
        var branch = await _dbContext.Branches
            .FirstOrDefaultAsync(item => item.Id == request.BranchId, cancellationToken);

        if (branch is null)
        {
            return Result<CourtDto>.NotFound("Branch not found.");
        }

        if (!branch.IsActive)
        {
            return Result<CourtDto>.Invalid("Courts cannot be added to an inactive branch.");
        }

        var name = request.Name.Trim();

        var nameExists = await _dbContext.Courts
            .AnyAsync(court => court.BranchId == branch.Id && court.Name == name, cancellationToken);

        if (nameExists)
        {
            return Result<CourtDto>.Conflict($"A court named '{name}' already exists in this branch.");
        }

        var newCourt = new Court
        {
            // Taken from the branch, never from the request.
            OrganizationId = branch.OrganizationId,
            BranchId = branch.Id,
            Name = name,
            CourtType = request.CourtType,
            Environment = request.Environment,
            Status = CourtStatus.Available,
            Notes = Clean(request.Notes)
        };

        _dbContext.Courts.Add(newCourt);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            _logger.LogWarning(exception, "Could not save court {Name}.", name);
            return Result<CourtDto>.Conflict($"A court named '{name}' already exists in this branch.");
        }

        return Result<CourtDto>.Ok(ToDto(newCourt, branch.Name));
    }

    public async Task<Result<CourtDto>> UpdateCourtAsync(
        Guid courtId,
        UpdateCourtRequest request,
        CancellationToken cancellationToken)
    {
        var court = await _dbContext.Courts
            .Include(item => item.Branch)
            .FirstOrDefaultAsync(item => item.Id == courtId, cancellationToken);

        if (court is null)
        {
            return Result<CourtDto>.NotFound("Court not found.");
        }

        var name = request.Name.Trim();

        var nameExists = await _dbContext.Courts
            .AnyAsync(
                item => item.BranchId == court.BranchId && item.Name == name && item.Id != courtId,
                cancellationToken);

        if (nameExists)
        {
            return Result<CourtDto>.Conflict($"A court named '{name}' already exists in this branch.");
        }

        court.Name = name;
        court.CourtType = request.CourtType;
        court.Environment = request.Environment;
        court.Status = request.Status;
        court.Notes = Clean(request.Notes);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            _logger.LogWarning(exception, "Could not update court {CourtId}.", courtId);
            return Result<CourtDto>.Conflict($"A court named '{name}' already exists in this branch.");
        }

        return Result<CourtDto>.Ok(ToDto(court, court.Branch.Name));
    }

    private static CourtDto ToDto(Court court, string branchName)
    {
        return new CourtDto
        {
            Id = court.Id,
            BranchId = court.BranchId,
            BranchName = branchName,
            Name = court.Name,
            CourtType = court.CourtType,
            Environment = court.Environment,
            Status = court.Status,
            Notes = court.Notes
        };
    }

    private static string? Clean(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
