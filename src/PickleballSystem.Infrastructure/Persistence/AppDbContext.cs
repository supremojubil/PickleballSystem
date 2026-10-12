using System.Reflection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Domain.Common;
using PickleballSystem.Domain.Entities;
using PickleballSystem.Infrastructure.Identity;

namespace PickleballSystem.Infrastructure.Persistence;

public class AppDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid> {
    private static readonly MethodInfo ApplyTenantFilterMethod = typeof(AppDbContext).GetMethod(
        nameof(ApplyTenantFilter),
        BindingFlags.NonPublic | BindingFlags.Instance)!;

    private readonly ITenantContext _tenantContext;

    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenantContext)
        : base(options) {
        _tenantContext = tenantContext;
    }

    public DbSet<Organization> Organizations => Set<Organization>();

    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Court> Courts => Set<Court>();
    public DbSet<BranchOperatingHours> OperatingHours => Set<BranchOperatingHours>();
    public DbSet<CourtRate> CourtRates => Set<CourtRate>();
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingPriceLine> BookingPriceLines => Set<BookingPriceLine>();
    public DbSet<BookingSlot> BookingSlots => Set<BookingSlot>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentRefund> PaymentRefunds => Set<PaymentRefund>();
    public DbSet<BookingPaymentGuard> BookingPaymentGuards => Set<BookingPaymentGuard>();
    public DbSet<StaffBranchAssignment> StaffBranchAssignments => Set<StaffBranchAssignment>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    // These two properties are read by the global query filters. EF evaluates them
    // per DbContext instance, so every request filters by its own organization.
    private Guid? CurrentOrganizationId => _tenantContext.OrganizationId;

    private bool IsSystemAdministrator => _tenantContext.IsSystemAdministrator;

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<NullableUtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder builder) {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        RenameIdentityTables(builder);
        ApplyTenantFilters(builder);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess) {
        ApplyAuditAndTenantRules();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default) {
        ApplyAuditAndTenantRules();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private static void RenameIdentityTables(ModelBuilder builder) {
        builder.Entity<ApplicationUser>().ToTable("Users");
        builder.Entity<ApplicationRole>().ToTable("Roles");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens");
    }

    /// <summary>
    /// Applies the tenant filter to EVERY entity that inherits TenantEntity, so a new
    /// entity cannot accidentally forget it. Organization is filtered by its own Id.
    /// </summary>
    private void ApplyTenantFilters(ModelBuilder builder) {
        builder.Entity<Organization>().HasQueryFilter(
            organization => IsSystemAdministrator || organization.Id == CurrentOrganizationId);

        var tenantEntityTypes = builder.Model
            .GetEntityTypes()
            .Where(entityType => typeof(TenantEntity).IsAssignableFrom(entityType.ClrType))
            .ToList();

        foreach (var entityType in tenantEntityTypes) {
            ApplyTenantFilterMethod
                .MakeGenericMethod(entityType.ClrType)
                .Invoke(this, new object[] { builder });
        }
    }

    private void ApplyTenantFilter<TEntity>(ModelBuilder builder)
        where TEntity : TenantEntity {
        builder.Entity<TEntity>().HasQueryFilter(
            entity => IsSystemAdministrator || entity.OrganizationId == CurrentOrganizationId);
    }

    private void ApplyAuditAndTenantRules() {
        // Make sure modifications are detected before we inspect entity states.
        ChangeTracker.DetectChanges();

        var now = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>()) {
            if (entry.State == EntityState.Added) {
                entry.Entity.CreatedAtUtc = now;
            }
            else if (entry.State == EntityState.Modified) {
                entry.Entity.UpdatedAtUtc = now;
            }
        }

        foreach (var entry in ChangeTracker.Entries<TenantEntity>()) {
            EnforceTenantRules(entry);
        }
    }

    /// <summary>
    /// Write-side protection (query filters only protect reads):
    /// - new records are stamped with the caller's organization,
    /// - a caller can never write into another organization,
    /// - OrganizationId can never be changed after creation.
    ///
    /// When there is NO tenant (anonymous onboarding or the startup seeder), the code
    /// is trusted to set OrganizationId explicitly. Only the registration flow does this;
    /// every other endpoint requires authentication.
    /// </summary>
    private void EnforceTenantRules(EntityEntry<TenantEntity> entry) {
        var tenantId = _tenantContext.OrganizationId;
        var isSystemAdministrator = _tenantContext.IsSystemAdministrator;
        var entityName = entry.Metadata.ClrType.Name;

        if (entry.State == EntityState.Added) {
            if (entry.Entity.OrganizationId == Guid.Empty) {
                if (tenantId is null) {
                    throw new InvalidOperationException(
                        $"Cannot save {entityName}: no organization is set on the record or on the current user.");
                }

                entry.Entity.OrganizationId = tenantId.Value;
            }
            else if (tenantId is not null
                && !isSystemAdministrator
                && entry.Entity.OrganizationId != tenantId.Value) {
                throw new InvalidOperationException(
                    $"Cross-tenant write blocked for {entityName}.");
            }

            return;
        }

        if (entry.State == EntityState.Modified || entry.State == EntityState.Deleted) {
            var originalOrganizationId = entry.OriginalValues.GetValue<Guid>(
                nameof(TenantEntity.OrganizationId));

            if (entry.Entity.OrganizationId != originalOrganizationId) {
                throw new InvalidOperationException(
                    $"OrganizationId of {entityName} cannot be changed.");
            }

            if (tenantId is not null
                && !isSystemAdministrator
                && originalOrganizationId != tenantId.Value) {
                throw new InvalidOperationException(
                    $"Cross-tenant write blocked for {entityName}.");
            }
        }
    }
}
