using IdentityManagement;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;
using Resources;

namespace Authorization;

// API, dosya ve kayıt işlemleri aynı güncel rol kontrolünü kullanır.
public sealed class OperationAuthorization(AuthenticationStateProvider authentication, UserAccessService access, IStringLocalizer<ResourceX> localizer)
{
    public async Task RequireAdministratorAsync()
    {
        var state = await authentication.GetAuthenticationStateAsync();
        var roles = await access.GetRolesAsync(state.User);
        if (roles?.Contains("SystemAdmin") != true)
            throw new UnauthorizedAccessException(localizer["AdministratorPermissionRequired"].Value);
    }
}
