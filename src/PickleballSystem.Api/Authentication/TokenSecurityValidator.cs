using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using PickleballSystem.Domain.Constants;
using PickleballSystem.Infrastructure.Persistence;

namespace PickleballSystem.Api.Authentication;

/// <summary>
/// Runs on every authenticated request, after the token signature and expiry are verified.
/// A token is only accepted while the user still exists, is active, belongs to an active
/// organization, and the token's security stamp matches the user's current stamp.
/// The stamp changes when a role changes, an account is deactivated or a password changes,
/// so those changes take effect immediately instead of when the token expires.
/// </summary>
public static class TokenSecurityValidator {
    private const string RejectedMessage = "The token is no longer valid. Please sign in again.";

    public static async Task ValidateAsync(TokenValidatedContext context) {
        var principal = context.Principal;
        var subject = principal?.FindFirst(AppClaimTypes.Subject)?.Value;
        var tokenStamp = principal?.FindFirst(AppClaimTypes.SecurityStamp)?.Value;

        if (!Guid.TryParse(subject, out var userId) || string.IsNullOrEmpty(tokenStamp)) {
            context.Fail(RejectedMessage);
            return;
        }

        var dbContext = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var cancellationToken = context.HttpContext.RequestAborted;

        var user = await dbContext.Users
            .AsNoTracking()
            .Where(item => item.Id == userId)
            .Select(item => new { item.IsActive, item.SecurityStamp, item.OrganizationId })
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null || !user.IsActive || user.SecurityStamp != tokenStamp) {
            context.Fail(RejectedMessage);
            return;
        }

        if (user.OrganizationId.HasValue) {
            // The tenant is not known yet at this point, so the tenant filter is bypassed on purpose.
            var organizationIsActive = await dbContext.Organizations
                .IgnoreQueryFilters()
                .AnyAsync(organization => organization.Id == user.OrganizationId.Value && organization.IsActive, cancellationToken);

            if (!organizationIsActive) {
                context.Fail(RejectedMessage);
            }
        }
    }
}
