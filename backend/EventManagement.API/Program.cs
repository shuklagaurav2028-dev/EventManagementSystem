using System.Text;
using System.Threading.RateLimiting;
using EventManagement.API.BackgroundJobs;
using EventManagement.API.Data;
using EventManagement.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// ------------------------------------------------------------------ services
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

// SQL Server / Azure SQL (retry handles Azure SQL serverless waking up from pause)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
            config.GetConnectionString("DefaultConnection"),
            sql => sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null))
        .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)));

// Business services (controllers stay thin)
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IWaitlistPromoter, WaitlistPromoter>();
builder.Services.AddScoped<IEventService, EventService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<IReportService, ReportService>();

if (config.GetValue("Jobs:RemindersEnabled", true))
    builder.Services.AddHostedService<ReminderJob>();

// JWT authentication
var jwtKey = config["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key is missing or shorter than 32 characters. " +
        "Local: dotnet user-secrets set \"Jwt:Key\" \"<long random string>\". Azure: App setting Jwt__Key.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // keep "sub", "role" as written in the token
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            ValidIssuer = config["Jwt:Issuer"],
            ValidAudience = config["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });
builder.Services.AddAuthorization();

// CORS (only needed when the React dev server runs on another port)
var origins = config.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? new[] { "http://localhost:5173" };
builder.Services.AddCors(o => o.AddPolicy("Frontend", p =>
    p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));

// Brute-force protection on login / register / forgot-password
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = config.GetValue("RateLimit:AuthPerMinute", 20),
            Window = TimeSpan.FromMinutes(1)
        }));
});

var app = builder.Build();

// ------------------------------------------------------------------ database
await InitialiseDatabaseAsync(app);

// ------------------------------------------------------------------ pipeline
app.UseExceptionHandler();

if (app.Environment.IsDevelopment() || config.GetValue<bool>("OpenApi:Enabled"))
    app.MapOpenApi();

if (!app.Environment.IsDevelopment()) app.UseHsts();
if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection(); // Azure also enforces HTTPS-only

app.UseDefaultFiles();
app.UseStaticFiles();     // serves the built React app from wwwroot (Azure single-app deployment)

app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Health endpoint for Azure health checks / monitoring
app.MapGet("/health", async (AppDbContext db) =>
{
    var dbOk = await db.Database.CanConnectAsync();
    return dbOk
        ? Results.Ok(new { status = "Healthy", database = "Connected", time = DateTime.UtcNow })
        : Results.Json(new { status = "Unhealthy", database = "Unreachable" }, statusCode: 503);
}).AllowAnonymous();

// Unknown API routes -> 404 JSON, everything else -> React router
app.MapFallback("/api/{**path}", () => Results.NotFound(new { message = "Endpoint not found." }));
app.MapFallbackToFile("index.html");

app.Run();

static async Task InitialiseDatabaseAsync(WebApplication app)
{
    var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
    if (!app.Configuration.GetValue("Database:MigrateOnStartup", true)) return;

    for (var attempt = 1; ; attempt++)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            await db.Database.MigrateAsync();
            await DbSeeder.EnsureAdminAsync(db, app.Configuration, logger);
            if (app.Configuration.GetValue<bool>("Seed:DemoData"))
                await DbSeeder.SeedDemoAsync(db, logger);
            return;
        }
        catch (Exception ex) when (attempt < 5)
        {
            logger.LogWarning(ex, "Database not ready (attempt {Attempt}/5), retrying...", attempt);
            await Task.Delay(TimeSpan.FromSeconds(5 * attempt));
        }
    }
}

// Needed so integration tests can use WebApplicationFactory<Program>
public partial class Program { }
