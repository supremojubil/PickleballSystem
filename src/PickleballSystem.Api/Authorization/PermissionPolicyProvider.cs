using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace PickleballSystem.Api.Authorization;

/// <summary>
/// Builds a policy on demand for any "Permission:Xxx.Yyy" policy name, so we do not have
/// to register one policy per permission. Unknown permissions simply fail (fail closed).
/// </summary>
public class PermissionPolicyProvider : DefaultAuthorizationPolicyProvider
{
    public PermissionPolicyProvider(IOptions<AuthorizationOptions> options)
        : base(options)
    {
    }

    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (policyName.StartsWith(HasPermissionAttribute.PolicyPrefix, StringComparison.Ordinal))
        {
            var permission = policyName.Substring(HasPermissionAttribute.PolicyPrefix.Length);

            return new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(new PermissionRequirement(permission))
                .Build();
        }

        return await base.GetPolicyAsync(policyName);
    }
}
