using EventManagement.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.API.Data;

public static class DbSeeder
{
    /// <summary>Creates the Super Admin from configuration (only when that e-mail does not exist yet).</summary>
    public static async Task EnsureAdminAsync(AppDbContext db, IConfiguration config, ILogger logger)
    {
        var email = config["BootstrapAdmin:Email"]?.Trim().ToLowerInvariant();
        var password = config["BootstrapAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

        var hasher = new PasswordHasher<User>();
        var admin = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (admin == null)
        {
            admin = new User { FullName = "Super Admin", Email = email, Role = AppRoles.SuperAdmin };
            admin.PasswordHash = hasher.HashPassword(admin, password);
            db.Users.Add(admin);
            logger.LogInformation("Bootstrap Super Admin created: {Email}", email);
        }
        else
        {
            admin.Role = AppRoles.SuperAdmin;
            admin.IsActive = true;
            if (config.GetValue<bool>("BootstrapAdmin:ResetPassword"))
                admin.PasswordHash = hasher.HashPassword(admin, password);
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Optional demo data (Seed:DemoData=true): one organiser, one participant and a few events.</summary>
    public static async Task SeedDemoAsync(AppDbContext db, ILogger logger)
    {
        if (await db.Events.AnyAsync()) return;

        var hasher = new PasswordHasher<User>();
        User Make(string name, string email, string role)
        {
            var u = new User { FullName = name, Email = email, Role = role };
            u.PasswordHash = hasher.HashPassword(u, "Demo@12345");
            return u;
        }

        var organiser = await db.Users.FirstOrDefaultAsync(u => u.Email == "organiser@demo.com")
                        ?? Make("Demo Organiser", "organiser@demo.com", AppRoles.Organiser);
        if (organiser.Id == 0) db.Users.Add(organiser);
        if (!await db.Users.AnyAsync(u => u.Email == "participant@demo.com"))
            db.Users.Add(Make("Demo Participant", "participant@demo.com", AppRoles.Participant));
        await db.SaveChangesAsync();

        var start = DateTime.UtcNow.Date.AddDays(14).AddHours(10);
        db.Events.AddRange(
            new Event { Title = ".NET Developer Workshop", Description = "Hands-on ASP.NET Core + EF Core workshop.", Category = "Workshop", StartDate = start, EndDate = start.AddHours(6), Location = "Indore - Seminar Hall A", Capacity = 100, Price = 500, Status = EventStatuses.Published, OrganiserId = organiser.Id },
            new Event { Title = "Cloud Hackathon 2027", Description = "24-hour hackathon on Azure.", Category = "Hackathon", StartDate = start.AddDays(7), EndDate = start.AddDays(8), Location = "Bhopal - Innovation Lab", Capacity = 3, Price = 0, Status = EventStatuses.Published, OrganiserId = organiser.Id },
            new Event { Title = "Tech Talk: Clean Architecture", Description = "Live webinar with Q&A.", Category = "Webinar", StartDate = start.AddDays(3), EndDate = start.AddDays(3).AddHours(2), Location = "Online (Teams)", Capacity = 500, Price = 0, Status = EventStatuses.Published, OrganiserId = organiser.Id },
            new Event { Title = "Annual Cultural Fest (draft)", Description = "Planning stage.", Category = "Cultural", StartDate = start.AddDays(30), EndDate = start.AddDays(30).AddHours(8), Location = "Main Auditorium", Capacity = 800, Price = 150, Status = EventStatuses.Draft, OrganiserId = organiser.Id });
        await db.SaveChangesAsync();
        logger.LogInformation("Demo data seeded (organiser@demo.com / participant@demo.com, password Demo@12345)");
    }
}
