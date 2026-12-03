using System.Security.Cryptography;
using System.Text;
using EventManagement.API.Common;
using EventManagement.API.Data;
using EventManagement.API.DTOs;
using EventManagement.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.API.Services;

public interface IAuthService
{
    Task<ServiceResult<UserDto>> RegisterAsync(RegisterRequest request);
    Task<ServiceResult<AuthResponse>> LoginAsync(LoginRequest request);
    Task<string?> CreatePasswordResetTokenAsync(string email);
    Task<ServiceResult<string>> ResetPasswordAsync(ResetPasswordRequest request);
    Task<ServiceResult<UserDto>> GetProfileAsync(int userId);
    Task<ServiceResult<UserDto>> UpdateProfileAsync(int userId, UpdateProfileRequest request);
    Task<List<UserDto>> ListUsersAsync();
    Task<ServiceResult<UserDto>> CreateUserAsync(CreateUserRequest request);
    Task<ServiceResult<UserDto>> ChangeRoleAsync(int actorId, int userId, string role);
    Task<ServiceResult<UserDto>> SetActiveAsync(int actorId, int userId, bool isActive);
}

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly ITokenService _tokens;
    private readonly PasswordHasher<User> _hasher = new();

    public AuthService(AppDbContext db, ITokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    private static string Normalise(string email) => email.Trim().ToLowerInvariant();

    private static UserDto ToDto(User u) =>
        new(u.Id, u.FullName, u.Email, u.Role, u.IsActive, u.CreatedAt);

    public async Task<ServiceResult<UserDto>> RegisterAsync(RegisterRequest request)
    {
        var email = Normalise(request.Email);
        if (await _db.Users.AnyAsync(u => u.Email == email))
            return ServiceResult<UserDto>.Conflict("Email already registered.");

        var user = new User { FullName = request.FullName.Trim(), Email = email, Role = AppRoles.Participant };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return ServiceResult<UserDto>.Created(ToDto(user));
    }

    public async Task<ServiceResult<AuthResponse>> LoginAsync(LoginRequest request)
    {
        var email = Normalise(request.Email);
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email && u.IsActive);
        if (user == null ||
            _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            // Same message for both cases so attackers cannot discover which emails exist.
            return ServiceResult<AuthResponse>.BadRequest("Invalid email or password.");
        }

        var (token, expires) = _tokens.CreateToken(user);
        return ServiceResult<AuthResponse>.Ok(
            new AuthResponse(token, expires, user.Id, user.FullName, user.Email, user.Role));
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public async Task<string?> CreatePasswordResetTokenAsync(string email)
    {
        var normalised = Normalise(email);
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == normalised && u.IsActive);
        if (user == null) return null;

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        user.ResetTokenHash = HashToken(token);
        user.ResetTokenExpiry = DateTime.UtcNow.AddMinutes(30);
        await _db.SaveChangesAsync();
        return token;
    }

    public async Task<ServiceResult<string>> ResetPasswordAsync(ResetPasswordRequest request)
    {
        var email = Normalise(request.Email);
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email && u.IsActive);

        if (user == null || user.ResetTokenHash == null || user.ResetTokenExpiry == null ||
            user.ResetTokenExpiry < DateTime.UtcNow ||
            user.ResetTokenHash != HashToken(request.Token.Trim().ToUpperInvariant()))
        {
            return ServiceResult<string>.BadRequest("Reset token is invalid or has expired.");
        }

        user.PasswordHash = _hasher.HashPassword(user, request.NewPassword);
        user.ResetTokenHash = null;
        user.ResetTokenExpiry = null;
        await _db.SaveChangesAsync();
        return ServiceResult<string>.Ok("Password has been reset. You can log in now.");
    }

    public async Task<ServiceResult<UserDto>> GetProfileAsync(int userId)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        return user == null ? ServiceResult<UserDto>.NotFound("User not found.") : ServiceResult<UserDto>.Ok(ToDto(user));
    }

    public async Task<ServiceResult<UserDto>> UpdateProfileAsync(int userId, UpdateProfileRequest request)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user == null) return ServiceResult<UserDto>.NotFound("User not found.");

        user.FullName = request.FullName.Trim();

        if (!string.IsNullOrEmpty(request.NewPassword))
        {
            if (string.IsNullOrEmpty(request.CurrentPassword) ||
                _hasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed)
            {
                return ServiceResult<UserDto>.BadRequest("Current password is incorrect.");
            }
            user.PasswordHash = _hasher.HashPassword(user, request.NewPassword);
        }

        await _db.SaveChangesAsync();
        return ServiceResult<UserDto>.Ok(ToDto(user));
    }

    public Task<List<UserDto>> ListUsersAsync() =>
        _db.Users.AsNoTracking()
            .OrderBy(u => u.Id)
            .Select(u => new UserDto(u.Id, u.FullName, u.Email, u.Role, u.IsActive, u.CreatedAt))
            .ToListAsync();

    public async Task<ServiceResult<UserDto>> CreateUserAsync(CreateUserRequest request)
    {
        if (!AppRoles.All.Contains(request.Role))
            return ServiceResult<UserDto>.BadRequest("Invalid role. Allowed: Super Admin, Event Organiser, Participant.");

        var email = Normalise(request.Email);
        if (await _db.Users.AnyAsync(u => u.Email == email))
            return ServiceResult<UserDto>.Conflict("Email already registered.");

        var user = new User { FullName = request.FullName.Trim(), Email = email, Role = request.Role };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return ServiceResult<UserDto>.Created(ToDto(user));
    }

    public async Task<ServiceResult<UserDto>> ChangeRoleAsync(int actorId, int userId, string role)
    {
        if (!AppRoles.All.Contains(role))
            return ServiceResult<UserDto>.BadRequest("Invalid role. Allowed: Super Admin, Event Organiser, Participant.");
        if (actorId == userId)
            return ServiceResult<UserDto>.BadRequest("You cannot change your own role.");

        var user = await _db.Users.FindAsync(userId);
        if (user == null) return ServiceResult<UserDto>.NotFound("User not found.");

        user.Role = role;
        await _db.SaveChangesAsync();
        return ServiceResult<UserDto>.Ok(ToDto(user));
    }

    public async Task<ServiceResult<UserDto>> SetActiveAsync(int actorId, int userId, bool isActive)
    {
        if (actorId == userId && !isActive)
            return ServiceResult<UserDto>.BadRequest("You cannot deactivate your own account.");

        var user = await _db.Users.FindAsync(userId);
        if (user == null) return ServiceResult<UserDto>.NotFound("User not found.");

        user.IsActive = isActive;
        await _db.SaveChangesAsync();
        return ServiceResult<UserDto>.Ok(ToDto(user));
    }
}
