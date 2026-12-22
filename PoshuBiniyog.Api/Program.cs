using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using PoshuBiniyog.API.Data;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// HttpContext
builder.Services.AddHttpContextAccessor();

// SQL Server Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseSqlServer(
        builder.Configuration.GetConnectionString(
            "DefaultConnection")
        ?? throw new InvalidOperationException(
            "DefaultConnection is missing.")
    );
});

// Controllers
builder.Services.AddControllers(options =>
{
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes
        = true;

    options.Filters.Add<WriteTransaction>();
});

// OpenAPI
builder.Services.AddOpenApi();

// Authentication
builder.Services.AddAuthentication(
    CookieAuthenticationDefaults.AuthenticationScheme
)
.AddCookie(options =>
{
    options.Cookie.Name = "PoshuBiniyogAuth";

    options.Cookie.HttpOnly = true;

    options.Cookie.SameSite = SameSiteMode.Lax;

    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;

    options.ExpireTimeSpan =
        TimeSpan.FromMinutes(30);

    options.SlidingExpiration = false;

    // Check active user
    options.Events.OnValidatePrincipal = async context =>
    {
        var db = context.HttpContext.RequestServices
            .GetRequiredService<ApplicationDbContext>();

        var principal = context.Principal;

        var userId = principal?
            .FindFirst(ClaimTypes.NameIdentifier)?.Value;

        var role = principal?
            .FindFirst(ClaimTypes.Role)?.Value;

        if (!int.TryParse(userId, out int id))
        {
            context.RejectPrincipal();
            return;
        }

        var validUser = await db.Users.AnyAsync(u =>
            u.Id == id &&
            u.IsActive &&
            u.Role == role
        );

        if (!validUser)
        {
            context.RejectPrincipal();
        }
    };

    // Unauthorized
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = 401;

        return Task.CompletedTask;
    };

    // Access Denied
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = 403;

        return Task.CompletedTask;
    };
});

// Authorization
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy =
        new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();

// Development
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Production
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

// Optional Database Initialization
if (builder.Configuration.GetValue<bool>(
    "InitializeDatabase"))
{
    using var scope = app.Services.CreateScope();

    var db = scope.ServiceProvider
        .GetRequiredService<ApplicationDbContext>();

    await db.Database.MigrateAsync();

    await FirstAdministrator.CreateAsync(
        db,
        builder.Configuration
    );
}

// Middleware
app.UseAuthentication();

app.UseAuthorization();

// API Health Check
app.MapGet("/ready", () => Results.Ok(
    "Poshu Biniyog API is running."
)).AllowAnonymous();

// Controllers
app.MapControllers();

app.Run();