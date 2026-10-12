using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Domain.Common;
using PickleballSystem.Domain.Entities;
using PickleballSystem.Infrastructure.Identity;

namespace PickleballSystem.Infrastructure.Auditing;

/// <summary>
/// Records every change to the important entities in the audit trail, automatically.
///
/// It runs inside SaveChanges and adds the audit rows to the SAME save, so they are written
/// in the same database transaction as the change itself: there is never a change without an
/// audit entry, and a change that fails or is rolled back leaves no entry. A developer cannot
/// forget to log a change to an audited entity. To audit a new entity, add it to AuditedEntities.
///
/// Nothing here queries the database: it only reads the EF change tracker.
/// </summary>
public class AuditSaveChangesInterceptor : SaveChangesInterceptor {
    /// <summary>Which entities are audited, and the name used in the action (Booking.Created, ...).</summary>
    private static readonly Dictionary<Type, string> AuditedEntities = new Dictionary<Type, string> {
        [typeof(Organization)] = "Organization",
        [typeof(Branch)] = "Branch",
        [typeof(BranchOperatingHours)] = "BranchOperatingHours",
        [typeof(Court)] = "Court",
        [typeof(CourtRate)] = "CourtRate",
        [typeof(Holiday)] = "Holiday",
        [typeof(Customer)] = "Customer",
        [typeof(Booking)] = "Booking",
        [typeof(Payment)] = "Payment",
        [typeof(PaymentRefund)] = "PaymentRefund",
        [typeof(StaffBranchAssignment)] = "StaffBranchAssignment",
        [typeof(ApplicationUser)] = "User",
        [typeof(IdentityUserRole<Guid>)] = "UserRole"
    };

    /// <summary>
    /// Never written to the trail: secrets (hashes, stamps), noise that changes on every login
    /// or save, and the bookkeeping timestamps (the entry has its own timestamp).
    /// </summary>
    private static readonly HashSet<string> IgnoredProperties = new HashSet<string> {
        "Id",
        "CreatedAtUtc",
        "UpdatedAtUtc",
        "PasswordHash",
        "SecurityStamp",
        "ConcurrencyStamp",
        "NormalizedUserName",
        "NormalizedEmail",
        "AccessFailedCount",
        "LockoutEnd",
        "LockoutEnabled",
        "TwoFactorEnabled",
        "PhoneNumberConfirmed"
    };

    private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ICurrentUser _currentUser;
    private readonly ITenantContext _tenantContext;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly TimeProvider _timeProvider;

    public AuditSaveChangesInterceptor(ICurrentUser currentUser, ITenantContext tenantContext, IHttpContextAccessor httpContextAccessor, TimeProvider timeProvider) {
        _currentUser = currentUser;
        _tenantContext = tenantContext;
        _httpContextAccessor = httpContextAccessor;
        _timeProvider = timeProvider;
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result) {
        if (eventData.Context is not null) {
            AddAuditLogs(eventData.Context);
        }

        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default) {
        if (eventData.Context is not null) {
            AddAuditLogs(eventData.Context);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void AddAuditLogs(DbContext context) {
        var entries = context.ChangeTracker
            .Entries()
            .Where(entry => (entry.State == EntityState.Added
                    || entry.State == EntityState.Modified
                    || entry.State == EntityState.Deleted)
                && AuditedEntities.ContainsKey(entry.Entity.GetType()))
            .ToList();

        if (entries.Count == 0) {
            return;
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;

        // Roles and users that Identity loaded for the operation are already tracked, so their
        // names and organizations can be read without another query.
        var roleNames = context.ChangeTracker
            .Entries<ApplicationRole>()
            .Where(entry => entry.Entity.Name != null)
            .GroupBy(entry => entry.Entity.Id)
            .ToDictionary(group => group.Key, group => group.First().Entity.Name!);

        var logs = new List<AuditLog>();

        foreach (var entry in entries) {
            var log = BuildLog(context, entry, now, roleNames);
            if (log is not null) {
                logs.Add(log);
            }
        }

        if (logs.Count > 0) {
            context.Set<AuditLog>().AddRange(logs);
        }
    }

    private AuditLog? BuildLog(DbContext context, EntityEntry entry, DateTime now, Dictionary<Guid, string> roleNames) {
        var entityName = AuditedEntities[entry.Entity.GetType()];
        var details = new Dictionary<string, object?>();
        string action;

        if (entry.State == EntityState.Added) {
            var values = Snapshot(entry, useOriginalValues: false);
            AddRoleName(entry, values, roleNames);

            details["values"] = values;
            action = $"{entityName}.Created";
        }
        else if (entry.State == EntityState.Deleted) {
            var values = Snapshot(entry, useOriginalValues: true);
            AddRoleName(entry, values, roleNames);

            details["values"] = values;
            action = $"{entityName}.Deleted";
        }
        else {
            var changes = ChangedProperties(entry);
            if (changes.Count == 0) {
                // Only ignored properties changed (for example a failed-login counter).
                return null;
            }

            details["changes"] = changes.ToDictionary(
                change => change.Key,
                change => new Dictionary<string, object?> {
                    ["old"] = change.Value.Old,
                    ["new"] = change.Value.New
                });

            action = ResolveUpdateAction(entityName, changes);
        }

        return new AuditLog {
            OccurredAtUtc = now,
            OrganizationId = ResolveOrganizationId(context, entry),
            UserId = _currentUser.UserId,
            UserEmail = _currentUser.Email,
            Action = action,
            EntityType = entityName,
            EntityId = ResolveEntityId(entry),
            Details = JsonSerializer.Serialize(details, JsonOptions),
            IpAddress = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString()
        };
    }

    private static Dictionary<string, object?> Snapshot(EntityEntry entry, bool useOriginalValues) {
        var values = new Dictionary<string, object?>();

        foreach (var property in entry.Properties) {
            if (IgnoredProperties.Contains(property.Metadata.Name)) {
                continue;
            }

            var value = useOriginalValues ? property.OriginalValue : property.CurrentValue;
            if (value is not null) {
                values[property.Metadata.Name] = value;
            }
        }

        return values;
    }

    private static Dictionary<string, (object? Old, object? New)> ChangedProperties(EntityEntry entry) {
        var changes = new Dictionary<string, (object? Old, object? New)>();

        foreach (var property in entry.Properties) {
            if (!property.IsModified || IgnoredProperties.Contains(property.Metadata.Name)) {
                continue;
            }

            if (!Equals(property.OriginalValue, property.CurrentValue)) {
                changes[property.Metadata.Name] = (property.OriginalValue, property.CurrentValue);
            }
        }

        return changes;
    }

    private static void AddRoleName(EntityEntry entry, Dictionary<string, object?> values, Dictionary<Guid, string> roleNames) {
        if (entry.Entity is IdentityUserRole<Guid> userRole
            && roleNames.TryGetValue(userRole.RoleId, out var roleName)) {
            values["RoleName"] = roleName;
        }
    }

    /// <summary>Gives the meaningful updates a readable action name (Booking.Cancelled, CourtRate.PriceChanged, ...).</summary>
    private static string ResolveUpdateAction(string entityName, Dictionary<string, (object? Old, object? New)> changes) {
        if (changes.TryGetValue("Status", out var status)) {
            return $"{entityName}.{status.New}";
        }

        if (entityName == "CourtRate" && changes.ContainsKey("HourlyRate")) {
            return "CourtRate.PriceChanged";
        }

        if (entityName == "User" && changes.TryGetValue("IsActive", out var isActive)) {
            return isActive.New is true ? "User.Activated" : "User.Deactivated";
        }

        return $"{entityName}.Updated";
    }

    private Guid? ResolveOrganizationId(DbContext context, EntityEntry entry) {
        Guid? organizationId = entry.Entity switch {
            TenantEntity tenantEntity => tenantEntity.OrganizationId,
            Organization organization => organization.Id,
            ApplicationUser user => user.OrganizationId,
            IdentityUserRole<Guid> userRole => context.ChangeTracker
                .Entries<ApplicationUser>()
                .FirstOrDefault(userEntry => userEntry.Entity.Id == userRole.UserId)
                ?.Entity.OrganizationId,
            _ => null
        };

        return organizationId ?? _tenantContext.OrganizationId;
    }

    private static string? ResolveEntityId(EntityEntry entry) {
        if (entry.Entity is IdentityUserRole<Guid> userRole) {
            return userRole.UserId.ToString();
        }

        var keyValues = entry.Properties
            .Where(property => property.Metadata.IsPrimaryKey())
            .Select(property => (property.CurrentValue ?? property.OriginalValue)?.ToString())
            .Where(value => value is not null);

        return string.Join(":", keyValues);
    }
}
