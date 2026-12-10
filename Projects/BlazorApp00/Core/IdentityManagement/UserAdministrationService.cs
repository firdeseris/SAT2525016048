using Navigation;
using System.Data;
using System.Security.Claims;
using BlazorApp00.Data;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IdentityManagement;

public sealed class UserAdministrationService(IServiceScopeFactory scopeFactory,
    AuthenticationStateProvider authenticationState, NavMenuService menu)
{
    public const int PageSize = 20;

    // Her işlem kendi scope'unu açar; circuit boyunca aynı DbContext paylaşılmaz.
    private async Task<ApplicationUser> RequireAdminAsync(IServiceProvider services)
    {
        var principal = (await authenticationState.GetAuthenticationStateAsync()).User;
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var actor = await users.GetUserAsync(principal);
        if (principal.Identity?.IsAuthenticated != true || actor is null || await users.IsLockedOutAsync(actor) ||
            !actor.EmailConfirmed || !await users.IsInRoleAsync(actor, NavMenuService.SystemAdmin) ||
            principal.FindFirstValue(users.Options.ClaimsIdentity.SecurityStampClaimType) != actor.SecurityStamp)
            throw new UnauthorizedAccessException("A current SystemAdmin session is required.");
        return actor;
    }

    public async Task<List<IdentityRole>> GetRolesAsync()
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        await RequireAdminAsync(scope.ServiceProvider);
        return await scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>()
            .Roles.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
    }

    public async Task<UserPage> GetUsersAsync(string search, int page)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        await RequireAdminAsync(scope.ServiceProvider);
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        search = search.Trim();
        var query = db.Users.AsNoTracking().Where(x => search == "" ||
            x.UserName!.Contains(search) || x.Email!.Contains(search));
        var total = await query.CountAsync();
        var users = await query.OrderBy(x => x.UserName).Skip((Math.Max(1, page) - 1) * PageSize)
            .Take(PageSize).ToListAsync();
        var ids = users.Select(x => x.Id).ToArray();
        var roles = await (from ur in db.UserRoles
                           join role in db.Roles on ur.RoleId equals role.Id
                           where ids.Contains(ur.UserId)
                           select new { ur.UserId, role.Name }).ToListAsync();
        return new(users.Select(x => new UserRow(x.Id, x.UserName ?? "", x.Email ?? "", x.EmailConfirmed,
            x.LockoutEnabled && x.LockoutEnd > DateTimeOffset.UtcNow,
            roles.Where(r => r.UserId == x.Id).Select(r => r.Name!).Order().ToArray())).ToList(), total);
    }

    public async Task SaveUserAsync(UserEditModel model)
    {
        System.ComponentModel.DataAnnotations.Validator.ValidateObject(model,
            new System.ComponentModel.DataAnnotations.ValidationContext(model), validateAllProperties: true);
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var actor = await RequireAdminAsync(scope.ServiceProvider);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = model.Id is null ? new ApplicationUser() : await FindUserAsync(users, model.Id);
        if (user.Id == actor.Id && (model.IsLocked || !model.EmailConfirmed))
            throw new InvalidOperationException("You cannot lock your own account or remove its email confirmation.");
        user.UserName = model.UserName.Trim();
        user.Email = model.Email.Trim();
        user.EmailConfirmed = model.EmailConfirmed;
        user.LockoutEnabled = true;
        user.LockoutEnd = model.IsLocked ? DateTimeOffset.UtcNow.AddYears(100) : null;
        if (model.Id is null)
        {
            if (string.IsNullOrWhiteSpace(model.Password))
                throw new InvalidOperationException("A password is required for a new user.");
            Check(await users.CreateAsync(user, model.Password));
        }
        else
        {
            Check(await users.UpdateAsync(user));
            if (!string.IsNullOrEmpty(model.Password))
                Check(await users.ResetPasswordAsync(user,
                    await users.GeneratePasswordResetTokenAsync(user), model.Password));
            Check(await users.UpdateSecurityStampAsync(user));
        }
        await transaction.CommitAsync();
        if (model.Id is not null) menu.NotifyChanged();
    }

    public async Task DeleteUserAsync(string id)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var actor = await RequireAdminAsync(scope.ServiceProvider);
        if (actor.Id == id) throw new InvalidOperationException("You cannot delete your own account.");
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Check(await users.DeleteAsync(await FindUserAsync(users, id)));
        await transaction.CommitAsync();
        menu.NotifyChanged();
    }

    public async Task<string[]> GetUserRolesAsync(string id)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        await RequireAdminAsync(scope.ServiceProvider);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        return [.. await users.GetRolesAsync(await FindUserAsync(users, id))];
    }

    public async Task SaveUserRolesAsync(string id, IEnumerable<string> selected)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var actor = await RequireAdminAsync(scope.ServiceProvider);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var names = selected.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (actor.Id == id && !names.Contains(NavMenuService.SystemAdmin, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("You cannot remove your own SystemAdmin role.");
        foreach (var name in names)
            if (!await roles.RoleExistsAsync(name)) throw new InvalidOperationException($"Role not found: {name}");
        var user = await FindUserAsync(users, id);
        var previous = await users.GetRolesAsync(user);
        Check(await users.RemoveFromRolesAsync(user, previous.Except(names, StringComparer.OrdinalIgnoreCase)));
        Check(await users.AddToRolesAsync(user, names.Except(previous, StringComparer.OrdinalIgnoreCase)));
        Check(await users.UpdateSecurityStampAsync(user));
        await transaction.CommitAsync();
        menu.NotifyChanged();
    }

    public async Task SaveRoleAsync(string? id, string name)
    {
        name = name.Trim();
        if (name.Length is 0 or > 64) throw new InvalidOperationException("Role names must contain 1-64 characters.");
        await using var scope = scopeFactory.CreateAsyncScope();
        await RequireAdminAsync(scope.ServiceProvider);
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        if (id is null) Check(await roles.CreateAsync(new IdentityRole(name)));
        else
        {
            var role = await roles.FindByIdAsync(id) ?? throw new InvalidOperationException("Role not found.");
            await EnsureRoleEditableAsync(role.Name!);
            if (await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>()
                    .GetUsersInRoleAsync(role.Name!) is { Count: > 0 })
                throw new InvalidOperationException("A role assigned to a user cannot be renamed.");
            role.Name = name;
            Check(await roles.UpdateAsync(role));
        }
    }

    public async Task DeleteRoleAsync(string id)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        await RequireAdminAsync(scope.ServiceProvider);
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var role = await roles.FindByIdAsync(id) ?? throw new InvalidOperationException("Role not found.");
        await EnsureRoleEditableAsync(role.Name!);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        if ((await users.GetUsersInRoleAsync(role.Name!)).Count > 0)
            throw new InvalidOperationException("A role assigned to a user cannot be deleted.");
        Check(await roles.DeleteAsync(role));
    }

    private async Task EnsureRoleEditableAsync(string name)
    {
        if (string.Equals(name, NavMenuService.SystemAdmin, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The SystemAdmin role cannot be changed or deleted.");
        if ((await menu.GetItemsAsync()).Any(x => x.Roles.Contains(name, StringComparer.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Remove this role from the menu permissions first.");
    }

    public async Task SaveNavMenuAsync(List<NavMenuItem> items)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        await RequireAdminAsync(scope.ServiceProvider);
        var names = (await scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>()
            .Roles.Select(x => x.Name!).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (items.Any(x => x.Roles.Any(role => !names.Contains(role))))
            throw new InvalidOperationException("One of the roles selected for the menu no longer exists in the database.");
        await menu.SaveAsync(items);
    }

    private static async Task<ApplicationUser> FindUserAsync(UserManager<ApplicationUser> users, string id)
        => await users.FindByIdAsync(id) ?? throw new InvalidOperationException("User not found.");

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(x => x.Description)));
    }
}
