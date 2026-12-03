using System.ComponentModel.DataAnnotations;

namespace EventManagement.API.DTOs;

public class RegisterRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;
}

public class LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class ForgotPasswordRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Token { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string NewPassword { get; set; } = string.Empty;
}

public class UpdateProfileRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Only needed when changing the password.</summary>
    public string? CurrentPassword { get; set; }

    [StringLength(100, MinimumLength = 8)]
    public string? NewPassword { get; set; }
}

public class CreateUserRequest : RegisterRequest
{
    [Required]
    public string Role { get; set; } = string.Empty;
}

public class ChangeRoleRequest
{
    [Required]
    public string Role { get; set; } = string.Empty;
}

public class SetStatusRequest
{
    public bool IsActive { get; set; }
}

public record AuthResponse(string Token, DateTime ExpiresAt, int UserId, string FullName, string Email, string Role);

public record UserDto(int Id, string FullName, string Email, string Role, bool IsActive, DateTime CreatedAt);
