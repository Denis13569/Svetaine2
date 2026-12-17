using System.ComponentModel.DataAnnotations;

namespace WindGuard.Api.Contracts;

public sealed class RegisterRequest
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    [Required, MinLength(12), MaxLength(128)]
    public string Password { get; set; } = "";

    [Required, StringLength(120, MinimumLength = 2)]
    public string DisplayName { get; set; } = "";
}

public sealed class LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required]
    public string Password { get; set; } = "";
}

public sealed class RefreshRequest
{
    [Required]
    public string RefreshToken { get; set; } = "";
}

public sealed class ChangeRoleRequest
{
    [Required, RegularExpression("^(administrator|manager|technician)$")]
    public string Role { get; set; } = "";
}

public sealed class MembershipRequest
{
    [Range(1, int.MaxValue)]
    public int UserId { get; set; }
}

public sealed class AssignmentRequest
{
    [Range(1, int.MaxValue)]
    public int TechnicianUserId { get; set; }
}
