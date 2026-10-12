using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Audit;
using PickleballSystem.Application.Common;
using PickleballSystem.Domain.Entities;
using PickleballSystem.Infrastructure.Persistence;

namespace PickleballSystem.Infrastructure.Services;

/// <summary>
/// Writes explicit audit events and reads the trail. There is deliberately no update or delete.
///
/// AuditLog is not a tenant entity (OrganizationId can be null), so the automatic tenant
/// query filter does not cover it. EVERY read below therefore filters on the caller's
/// organization explicitly. Do not query AuditLogs from anywhere else.
/// </summary>
public class AuditService : IAuditService {
    private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly AppDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly ITenantContext _tenantContext;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AuditService> _logger;

    public AuditService(AppDbContext dbContext, ICurrentUser currentUser, ITenantContext tenantContext, IHttpContextAccessor httpContextAccessor, TimeProvider timeProvider, ILogger<AuditService> logger) {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _tenantContext = tenantContext;
        _httpContextAccessor = httpContextAccessor;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task LogEventAsync(AuditEvent auditEvent, CancellationToken cancellationToken) {
        var log = new AuditLog {
            OccurredAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
            OrganizationId = auditEvent.OrganizationId ?? _tenantContext.OrganizationId,
            UserId = auditEvent.UserId ?? _currentUser.UserId,
            UserEmail = Truncate(auditEvent.UserEmail ?? _currentUser.Email, 256),
            Action = Truncate(auditEvent.Action, 100) ?? "Unknown",
            EntityType = Truncate(auditEvent.EntityType, 100),
            EntityId = Truncate(auditEvent.EntityId, 100),
            Details = auditEvent.Details is null ? null : JsonSerializer.Serialize(auditEvent.Details, JsonOptions),
            IpAddress = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString()
        };

        try {
            _dbContext.AuditLogs.Add(log);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException) {
            // An audit entry that cannot be written must not break a login or a password change.
            _dbContext.Entry(log).State = EntityState.Detached;
            _logger.LogError(exception, "Could not write audit event {Action}.", auditEvent.Action);
        }
    }

    public async Task<PagedResult<AuditLogDto>> SearchAsync(AuditLogSearchRequest request, CancellationToken cancellationToken) {
        var query = ScopedQuery(request.OrganizationId);

        if (query is null) {
            return new PagedResult<AuditLogDto> { Page = request.Page, PageSize = request.PageSize };
        }

        if (request.FromUtc.HasValue) {
            var from = AsUtc(request.FromUtc.Value);
            query = query.Where(log => log.OccurredAtUtc >= from);
        }

        if (request.ToUtc.HasValue) {
            var to = AsUtc(request.ToUtc.Value);
            query = query.Where(log => log.OccurredAtUtc <= to);
        }

        if (request.UserId.HasValue) {
            var userId = request.UserId.Value;
            query = query.Where(log => log.UserId == userId);
        }

        if (!string.IsNullOrWhiteSpace(request.Action)) {
            var action = request.Action.Trim();
            query = query.Where(log => log.Action.StartsWith(action));
        }

        if (!string.IsNullOrWhiteSpace(request.EntityType)) {
            var entityType = request.EntityType.Trim();
            query = query.Where(log => log.EntityType == entityType);
        }

        if (!string.IsNullOrWhiteSpace(request.EntityId)) {
            var entityId = request.EntityId.Trim();
            query = query.Where(log => log.EntityId == entityId);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var logs = await query
            .OrderByDescending(log => log.OccurredAtUtc)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<AuditLogDto> {
            Items = logs.Select(ToDto).ToList(),
            Page = request.Page,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<Result<AuditLogDto>> GetAsync(Guid auditLogId, CancellationToken cancellationToken) {
        var query = ScopedQuery(null);

        var log = query is null
            ? null
            : await query.FirstOrDefaultAsync(item => item.Id == auditLogId, cancellationToken);

        if (log is null) {
            return Result<AuditLogDto>.NotFound("Audit entry not found.");
        }

        return Result<AuditLogDto>.Ok(ToDto(log));
    }

    /// <summary>
    /// The only door to AuditLogs for reading: an organization user sees only the entries of their
    /// own organization. A system administrator sees everything (optionally narrowed to one
    /// organization). A caller with no organization sees nothing.
    /// </summary>
    private IQueryable<AuditLog>? ScopedQuery(Guid? requestedOrganizationId) {
        IQueryable<AuditLog> query = _dbContext.AuditLogs.AsNoTracking();

        if (_tenantContext.IsSystemAdministrator) {
            if (requestedOrganizationId.HasValue) {
                var organizationId = requestedOrganizationId.Value;
                query = query.Where(log => log.OrganizationId == organizationId);
            }

            return query;
        }

        var callerOrganizationId = _tenantContext.OrganizationId;
        if (callerOrganizationId is null) {
            return null;
        }

        var ownOrganizationId = callerOrganizationId.Value;
        return query.Where(log => log.OrganizationId == ownOrganizationId);
    }

    private static DateTime AsUtc(DateTime value) {
        return value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }

    private static string? Truncate(string? value, int maxLength) {
        if (string.IsNullOrEmpty(value)) {
            return value;
        }

        return value.Length <= maxLength ? value : value.Substring(0, maxLength);
    }

    private static AuditLogDto ToDto(AuditLog log) {
        return new AuditLogDto {
            Id = log.Id,
            OccurredAtUtc = log.OccurredAtUtc,
            UserId = log.UserId,
            UserEmail = log.UserEmail,
            Action = log.Action,
            EntityType = log.EntityType,
            EntityId = log.EntityId,
            Details = log.Details,
            IpAddress = log.IpAddress
        };
    }
}
