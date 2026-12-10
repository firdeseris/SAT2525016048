using System.ComponentModel.DataAnnotations;

namespace IdentityManagement;

public sealed class UserEditModel
{
    public string? Id { get; set; }
    [Required(ErrorMessage = "Username is required."), StringLength(256, ErrorMessage = "Username cannot exceed 256 characters.")]
    public string UserName { get; set; } = "";
    [Required(ErrorMessage = "Email is required."), EmailAddress(ErrorMessage = "Enter a valid email address."),
        StringLength(256, ErrorMessage = "Email cannot exceed 256 characters.")]
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
    public bool EmailConfirmed { get; set; } = true;
    public bool IsLocked { get; set; }
}
