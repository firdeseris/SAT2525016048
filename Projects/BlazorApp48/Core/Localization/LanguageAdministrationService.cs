using IdentityManagement;
using Navigation;
using System.Data;
using Microsoft.AspNetCore.Components.Authorization;

namespace Localization;

public sealed class LanguageAdministrationService(
    LanguageFiles files, AuthenticationStateProvider authentication, UserAccessService access)
{
    private async Task RequireAdminAsync()
    {
        var principal = (await authentication.GetAuthenticationStateAsync()).User;
        var roles = await access.GetRolesAsync(principal);
        if (roles?.Contains(NavMenuService.SystemAdmin) != true)
            throw new UnauthorizedAccessException("The SystemAdmin role is required for this operation.");
    }

    public async Task<DataTable> LoadAsync()
    {
        await RequireAdminAsync();
        return files.CreateTable();
    }

    public async Task<DataTable> SaveAsync(DataTable table)
    {
        await RequireAdminAsync();
        files.Save(table);
        return files.CreateTable();
    }
}
