using EventManagement.API.Common;
using EventManagement.API.DTOs;
using EventManagement.API.Models;
using EventManagement.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EventManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly IConfiguration _config;

    public AuthController(IAuthService auth, IConfiguration config)
    {
        _auth = auth;
        _config = config;
    }

    /// <summary>Public self-registration. New accounts are always Participants.</summary>
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var result = await _auth.RegisterAsync(request);
        return result.Succeeded
            ? StatusCode(StatusCodes.Status201Created, new { message = "Registration successful." })
            : this.ToActionResult(result);
    }

    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var result = await _auth.LoginAsync(request);
        return result.Succeeded
            ? Ok(result.Value)
            : Unauthorized(new { message = result.Error });
    }

    /// <summary>
    /// Starts a password reset. The response is always the same so e-mail addresses cannot be probed.
    /// In a real deployment the token is e-mailed; for the demo it is returned when Auth:ReturnResetToken=true.
    /// </summary>
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request)
    {
        var token = await _auth.CreatePasswordResetTokenAsync(request.Email);
        var expose = _config.GetValue<bool>("Auth:ReturnResetToken");

        return Ok(new
        {
            message = "If that e-mail is registered, a reset token has been generated.",
            resetToken = expose ? token : null
        });
    }

    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
    {
        var result = await _auth.ResetPasswordAsync(request);
        return result.Succeeded ? Ok(new { message = result.Value }) : this.ToActionResult(result);
    }

    // ---------------------------------------------------------------- profile
    [Authorize]
    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile() =>
        this.ToActionResult(await _auth.GetProfileAsync(User.GetUserId()!.Value));

    [Authorize]
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile(UpdateProfileRequest request) =>
        this.ToActionResult(await _auth.UpdateProfileAsync(User.GetUserId()!.Value, request));

    // ---------------------------------------------------------------- Super Admin: user management
    [Authorize(Roles = AppRoles.SuperAdmin)]
    [HttpGet("users")]
    public async Task<IActionResult> GetUsers() => Ok(await _auth.ListUsersAsync());

    [Authorize(Roles = AppRoles.SuperAdmin)]
    [HttpPost("users")]
    public async Task<IActionResult> CreateUser(CreateUserRequest request) =>
        this.ToActionResult(await _auth.CreateUserAsync(request));

    [Authorize(Roles = AppRoles.SuperAdmin)]
    [HttpPut("users/{id:int}/role")]
    public async Task<IActionResult> ChangeUserRole(int id, ChangeRoleRequest request) =>
        this.ToActionResult(await _auth.ChangeRoleAsync(User.GetUserId()!.Value, id, request.Role));

    [Authorize(Roles = AppRoles.SuperAdmin)]
    [HttpPut("users/{id:int}/status")]
    public async Task<IActionResult> SetUserStatus(int id, SetStatusRequest request) =>
        this.ToActionResult(await _auth.SetActiveAsync(User.GetUserId()!.Value, id, request.IsActive));
}
