using Microsoft.AspNetCore.Mvc;
using PickleballSystem.Api.Authorization;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Application.Audit;
using PickleballSystem.Application.Common;
using PickleballSystem.Domain.Constants;

namespace PickleballSystem.Api.Controllers;

/// <summary>
/// Read-only on purpose: the audit trail has no create, update or delete endpoints.
/// Entries are written by the system itself.
/// </summary>
[Route("api/audit-logs")]
public class AuditLogsController : ApiControllerBase {
    private readonly IAuditService _auditService;

    public AuditLogsController(IAuditService auditService) {
        _auditService = auditService;
    }

    /// <summary>Searches the audit trail of your organization, newest first.</summary>
    [HttpGet]
    [HasPermission(Permissions.AuditLog.View)]
    public async Task<ActionResult<PagedResult<AuditLogDto>>> SearchAuditLogs([FromQuery] AuditLogSearchRequest request, CancellationToken cancellationToken) {
        var result = await _auditService.SearchAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.AuditLog.View)]
    public async Task<ActionResult<AuditLogDto>> GetAuditLog(Guid id, CancellationToken cancellationToken) {
        var result = await _auditService.GetAsync(id, cancellationToken);
        return ToActionResult(result);
    }
}
