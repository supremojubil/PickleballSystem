using PickleballSystem.Application.Audit;
using PickleballSystem.Application.Common;

namespace PickleballSystem.Application.Abstractions;

public interface IAuditService {
    /// <summary>
    /// Writes an event that is not a database change (login, password reset, ...).
    /// Call it AFTER the business operation has been saved. A failure to write the entry is
    /// logged but never breaks the operation that triggered it.
    /// Database changes to important records are audited automatically.
    /// </summary>
    Task LogEventAsync(AuditEvent auditEvent, CancellationToken cancellationToken);

    Task<PagedResult<AuditLogDto>> SearchAsync(AuditLogSearchRequest request, CancellationToken cancellationToken);

    Task<Result<AuditLogDto>> GetAsync(Guid auditLogId, CancellationToken cancellationToken);
}
