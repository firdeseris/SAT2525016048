using System.ComponentModel.DataAnnotations;
using Attributes;

namespace IdentityManagement;

public sealed class UserEditModel
{
    public string? Id { get; set; }
    [LocalizedRequired("UserNameRequired"), LocalizedStringLength(256, 1, "UserNameLength")]
    public string UserName { get; set; } = "";
    [LocalizedRequired("EmailRequired"), LocalizedEmailAddress("EmailInvalid"),
        LocalizedStringLength(256, 1, "EmailLength")]
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
    public bool EmailConfirmed { get; set; } = true;
    public bool IsLocked { get; set; }
}
