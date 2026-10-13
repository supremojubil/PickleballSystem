using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PickleballSystem.Application.Abstractions;
using PickleballSystem.Infrastructure.Authentication;
using PickleballSystem.Infrastructure.Identity;
using PickleballSystem.Infrastructure.Initialization;
using PickleballSystem.Infrastructure.Persistence;
using PickleballSystem.Infrastructure.Services;
using PickleballSystem.Infrastructure.Auditing;

namespace PickleballSystem.Infrastructure;

public static class DependencyInjection {
    /// <summary>
    /// Requires the host to register ITenantContext (the Api project does this).
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration) {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString)) {
            throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured. Set it with user-secrets or an environment variable.");
        }

        // A fixed server version avoids opening a database connection at startup
        // (which would also break EF design-time tooling when MySQL is offline).
        var serverVersion = new MySqlServerVersion(Version.Parse(configuration["Database:MySqlServerVersion"] ?? "8.0.36"));
        //services.AddDbContext<AppDbContext>(options => options.UseMySql(connectionString, serverVersion));

        services.AddScoped<AuditSaveChangesInterceptor>();
        services.AddDbContext<AppDbContext>((serviceProvider, options) => {
            options.UseMySql(connectionString, serverVersion);
            options.AddInterceptors(serviceProvider.GetRequiredService<AuditSaveChangesInterceptor>());
        });

        services
            .AddIdentityCore<ApplicationUser>(options => {
                options.User.RequireUniqueEmail = true;

                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;

                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        services
            .AddOptions<JwtSettings>()
            .Bind(configuration.GetSection(JwtSettings.SectionName))
            .Validate(settings => !string.IsNullOrWhiteSpace(settings.SigningKey) && settings.SigningKey.Length >= 32,
                "Jwt:SigningKey must be at least 32 characters long.")
            .Validate(settings => !string.IsNullOrWhiteSpace(settings.Issuer) && !string.IsNullOrWhiteSpace(settings.Audience),
                "Jwt:Issuer and Jwt:Audience are required.")
            .ValidateOnStart();

        services.AddSingleton<JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IBranchService, BranchService>();
        services.AddScoped<ICourtService, CourtService>();
        services.AddScoped<ICourtRateService, CourtRateService>();
        services.AddScoped<IHolidayService, HolidayService>();
        services.AddScoped<IPricingService, PricingService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IAvailabilityService, AvailabilityService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddHostedService<DatabaseInitializer>();

        return services;
    }
}
