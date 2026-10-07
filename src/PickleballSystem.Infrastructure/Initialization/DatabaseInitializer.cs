using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PickleballSystem.Domain.Constants;
using PickleballSystem.Infrastructure.Identity;
using PickleballSystem.Infrastructure.Persistence;

namespace PickleballSystem.Infrastructure.Initialization;

/// <summary>
/// Runs when the host starts (not while EF design-time tools build the host):
/// optionally applies migrations, seeds roles with their default permissions,
/// and optionally creates the first system administrator.
/// </summary>
public class DatabaseInitializer : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(
        IServiceProvider serviceProvider,
        IConfiguration configuration,
        ILogger<DatabaseInitializer> logger)
    {
        _serviceProvider = serviceProvider;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();

        if (_configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await dbContext.Database.MigrateAsync(cancellationToken);
            _logger.LogInformation("Database migrations applied.");
        }

        await SeedRolesAsync(scope.ServiceProvider);
        await SeedSystemAdministratorAsync(scope.ServiceProvider);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    private async Task SeedRolesAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();

        foreach (var (roleName, permissions) in RolePermissions.ByRole)
        {
            var role = await roleManager.FindByNameAsync(roleName);

            if (role is null)
            {
                role = new ApplicationRole { Name = roleName };
                var createResult = await roleManager.CreateAsync(role);
                ThrowIfFailed(createResult, $"create role {roleName}");
            }

            var existingClaims = await roleManager.GetClaimsAsync(role);
            var existingPermissions = existingClaims
                .Where(claim => claim.Type == AppClaimTypes.Permission)
                .Select(claim => claim.Value)
                .ToHashSet();

            foreach (var permission in permissions.Where(permission => !existingPermissions.Contains(permission)))
            {
                var addResult = await roleManager.AddClaimAsync(
                    role,
                    new Claim(AppClaimTypes.Permission, permission));

                ThrowIfFailed(addResult, $"add permission {permission} to {roleName}");
            }
        }
    }

    private async Task SeedSystemAdministratorAsync(IServiceProvider services)
    {
        var email = _configuration["SystemAdmin:Email"];
        var password = _configuration["SystemAdmin:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return;
        }

        var administrator = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = "System Administrator",
            OrganizationId = null,
            IsActive = true
        };

        var createResult = await userManager.CreateAsync(administrator, password);
        ThrowIfFailed(createResult, "create the system administrator");

        var roleResult = await userManager.AddToRoleAsync(administrator, Roles.SystemAdministrator);
        ThrowIfFailed(roleResult, "assign the system administrator role");

        _logger.LogInformation("System administrator {Email} created.", email);
    }

    private static void ThrowIfFailed(IdentityResult result, string action)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = string.Join("; ", result.Errors.Select(error => error.Description));
        throw new InvalidOperationException($"Database initialization failed to {action}: {errors}");
    }
}
