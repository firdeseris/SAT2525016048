using System.Security.Claims;
using BlazorApp00.Data;
using Microsoft.AspNetCore.Identity;

namespace IdentityManagement;

// Cookie içindeki eski roller yerine güncel kullanıcı ve rolleri okur.
public sealed class UserAccessService(IServiceScopeFactory scopeFactory)
{
    public async Task<IReadOnlySet<string>?> GetRolesAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true) return null;
        await using var scope = scopeFactory.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.GetUserAsync(principal);
        if (user is null || await users.IsLockedOutAsync(user) ||
            users.Options.SignIn.RequireConfirmedAccount && !user.EmailConfirmed ||
            principal.FindFirstValue(users.Options.ClaimsIdentity.SecurityStampClaimType) != user.SecurityStamp)
            return null;
        return (await users.GetRolesAsync(user)).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
