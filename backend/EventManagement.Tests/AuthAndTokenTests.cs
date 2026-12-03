using System.IdentityModel.Tokens.Jwt;
using EventManagement.API.Common;
using EventManagement.API.DTOs;
using EventManagement.API.Models;
using EventManagement.API.Services;
using Microsoft.Extensions.Configuration;

namespace EventManagement.Tests;

public class AuthAndTokenTests
{
    private static IConfiguration Config(string? key = "unit-test-secret-key-that-is-at-least-32-chars!") =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = key,
            ["Jwt:Issuer"] = "issuer",
            ["Jwt:Audience"] = "aud",
            ["Jwt:ExpiryInMinutes"] = "30"
        }).Build();

    [Fact]
    public void Token_contains_user_id_role_and_a_future_expiry()
    {
        var user = new User { Id = 7, Email = "a@b.com", FullName = "A B", Role = AppRoles.Organiser };

        var (token, expires) = new TokenService(Config()).CreateToken(user);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal("7", jwt.Claims.First(c => c.Type == "sub").Value);
        Assert.Equal(AppRoles.Organiser, jwt.Claims.First(c => c.Type == "role").Value);
        Assert.True(expires > DateTime.UtcNow.AddMinutes(25) && expires < DateTime.UtcNow.AddMinutes(35));
    }

    [Fact]
    public void Short_or_missing_key_is_refused()
    {
        var user = new User { Id = 1, Email = "a@b.com", Role = AppRoles.Participant };
        Assert.Throws<InvalidOperationException>(() => new TokenService(Config("short")).CreateToken(user));
        Assert.Throws<InvalidOperationException>(() => new TokenService(Config(null)).CreateToken(user));
    }

    private static AuthService NewAuth(TestContext t) => new(t.Db, new TokenService(Config()));

    [Fact]
    public async Task Register_then_login_works_and_email_is_case_insensitive()
    {
        var t = new TestContext();
        var auth = NewAuth(t);

        var reg = await auth.RegisterAsync(new RegisterRequest { FullName = "Gaurav", Email = "Gaurav@Test.com", Password = "Passw0rd!" });
        var login = await auth.LoginAsync(new LoginRequest { Email = "gaurav@test.COM", Password = "Passw0rd!" });

        Assert.Equal(ResultStatus.Created, reg.Status);
        Assert.Equal(AppRoles.Participant, reg.Value!.Role);
        Assert.True(login.Succeeded);
        Assert.False(string.IsNullOrEmpty(login.Value!.Token));
    }

    [Fact]
    public async Task Duplicate_email_and_wrong_password_are_rejected()
    {
        var t = new TestContext();
        var auth = NewAuth(t);
        var req = new RegisterRequest { FullName = "Gaurav", Email = "g@test.com", Password = "Passw0rd!" };
        await auth.RegisterAsync(req);

        Assert.Equal(ResultStatus.Conflict, (await auth.RegisterAsync(req)).Status);
        Assert.False((await auth.LoginAsync(new LoginRequest { Email = "g@test.com", Password = "wrong-password" })).Succeeded);
    }

    [Fact]
    public async Task Deactivated_users_cannot_log_in()
    {
        var t = new TestContext();
        var auth = NewAuth(t);
        var admin = t.AddUser("Root", AppRoles.SuperAdmin);
        var reg = await auth.RegisterAsync(new RegisterRequest { FullName = "Gaurav", Email = "g@test.com", Password = "Passw0rd!" });

        await auth.SetActiveAsync(admin.Id, reg.Value!.Id, false);

        Assert.False((await auth.LoginAsync(new LoginRequest { Email = "g@test.com", Password = "Passw0rd!" })).Succeeded);
    }

    [Fact]
    public async Task Password_reset_token_works_once()
    {
        var t = new TestContext();
        var auth = NewAuth(t);
        await auth.RegisterAsync(new RegisterRequest { FullName = "Gaurav", Email = "g@test.com", Password = "OldPass123" });

        var token = await auth.CreatePasswordResetTokenAsync("g@test.com");
        Assert.NotNull(token);

        var bad = await auth.ResetPasswordAsync(new ResetPasswordRequest { Email = "g@test.com", Token = "WRONG", NewPassword = "NewPass123" });
        var good = await auth.ResetPasswordAsync(new ResetPasswordRequest { Email = "g@test.com", Token = token!, NewPassword = "NewPass123" });
        var reuse = await auth.ResetPasswordAsync(new ResetPasswordRequest { Email = "g@test.com", Token = token!, NewPassword = "Another123" });

        Assert.False(bad.Succeeded);
        Assert.True(good.Succeeded);
        Assert.False(reuse.Succeeded);
        Assert.True((await auth.LoginAsync(new LoginRequest { Email = "g@test.com", Password = "NewPass123" })).Succeeded);
    }

    [Fact]
    public async Task Admin_cannot_demote_or_deactivate_self_and_invalid_roles_are_rejected()
    {
        var t = new TestContext();
        var auth = NewAuth(t);
        var admin = t.AddUser("Root", AppRoles.SuperAdmin);
        var user = t.AddUser("Paul");

        Assert.Equal(ResultStatus.BadRequest, (await auth.ChangeRoleAsync(admin.Id, admin.Id, AppRoles.Participant)).Status);
        Assert.Equal(ResultStatus.BadRequest, (await auth.SetActiveAsync(admin.Id, admin.Id, false)).Status);
        Assert.Equal(ResultStatus.BadRequest, (await auth.ChangeRoleAsync(admin.Id, user.Id, "Hacker")).Status);
        Assert.Equal(AppRoles.Organiser, (await auth.ChangeRoleAsync(admin.Id, user.Id, AppRoles.Organiser)).Value!.Role);
    }

    [Fact]
    public async Task Profile_password_change_needs_current_password()
    {
        var t = new TestContext();
        var auth = NewAuth(t);
        var reg = await auth.RegisterAsync(new RegisterRequest { FullName = "Gaurav", Email = "g@test.com", Password = "OldPass123" });
        var id = reg.Value!.Id;

        var wrong = await auth.UpdateProfileAsync(id, new UpdateProfileRequest { FullName = "G", CurrentPassword = "nope", NewPassword = "NewPass123" });
        var ok = await auth.UpdateProfileAsync(id, new UpdateProfileRequest { FullName = "Gaurav K", CurrentPassword = "OldPass123", NewPassword = "NewPass123" });

        Assert.Equal(ResultStatus.BadRequest, wrong.Status);
        Assert.Equal("Gaurav K", ok.Value!.FullName);
        Assert.True((await auth.LoginAsync(new LoginRequest { Email = "g@test.com", Password = "NewPass123" })).Succeeded);
    }
}
