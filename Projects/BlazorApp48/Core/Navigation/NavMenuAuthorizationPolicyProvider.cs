using IdentityManagement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Navigation;

public sealed record NavMenuRequirement(string Url) : IAuthorizationRequirement;

public sealed class NavMenuAuthorizationPolicyProvider(IOptions<AuthorizationOptions> options)
    : DefaultAuthorizationPolicyProvider(options)
{
    public override Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
        => policyName.StartsWith(NavMenuAuthorizeAttribute.PolicyPrefix, StringComparison.OrdinalIgnoreCase)
            ? Task.FromResult<AuthorizationPolicy?>(new AuthorizationPolicyBuilder()
                .AddRequirements(new NavMenuRequirement(NavMenuService.NormalizeUrl(
                    policyName[NavMenuAuthorizeAttribute.PolicyPrefix.Length..])))
                .Build())
            : base.GetPolicyAsync(policyName);
}

public sealed class NavMenuAuthorizationHandler(NavMenuService menu, UserAccessService access)
    : AuthorizationHandler<NavMenuRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, NavMenuRequirement requirement)
    {
        var item = (await menu.GetItemsAsync()).SingleOrDefault(x => x.Url == requirement.Url);
        var roles = await access.GetRolesAsync(context.User);
        if (NavMenuService.CanAccess(item, roles)) context.Succeed(requirement);
    }
}
