namespace IdentityManagement;

public sealed record UserRow(string Id, string UserName, string Email, bool EmailConfirmed,
    bool IsLocked, string[] Roles);
