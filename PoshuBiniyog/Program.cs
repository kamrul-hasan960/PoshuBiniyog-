using Microsoft.AspNetCore.Authentication.Cookies;
using PoshuBiniyog.Components;
using PoshuBiniyog.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options =>
    {
        options.DetailedErrors =
            builder.Environment.IsDevelopment();
    });

// Existing Cookie Authentication

builder.Services.AddAuthentication(
    CookieAuthenticationDefaults.AuthenticationScheme
)
.AddCookie(options =>
{
    options.Cookie.Name = "PoshuBiniyogWebAuth.v2";

    options.Cookie.HttpOnly = true;

    options.Cookie.SameSite = SameSiteMode.Lax;

    options.Cookie.SecurePolicy =
        builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;

    options.LoginPath = "/login";

    options.AccessDeniedPath = "/access-denied";

    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);

    options.SlidingExpiration = false;
});

// Google Authentication

builder.Services.AddGoogleLogin(
    builder.Configuration
);

// Authorization

builder.Services.AddAuthorization();

builder.Services.AddCascadingAuthenticationState();

// API HttpClient

builder.Services.AddHttpClient(
    "PoshuBiniyogAPI",
    client =>
    {
        client.BaseAddress = new Uri(
            builder.Configuration["ApiSettings:BaseUrl"]
            ?? throw new InvalidOperationException(
                "API BaseUrl is missing.")
        );

        client.Timeout = TimeSpan.FromSeconds(25);
    }
)
.ConfigurePrimaryHttpMessageHandler(
    () => new HttpClientHandler
    {
        UseCookies = false,
        AllowAutoRedirect = false
    }
);

builder.Services.AddScoped<ApiService>();

var app = builder.Build();

// Production Exception Handling

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(
        "/Error",
        createScopeForErrors: true
    );

    app.UseHsts();

    app.UseHttpsRedirection();
}

app.UseAuthentication();

app.UseAuthorization();

app.UseAntiforgery();

app.MapStaticAssets();

// Normal Login and Logout

app.MapAccountRoutes();

// Google Login

app.MapGoogleAccountRoutes();

// Existing Image Proxy

app.MapGet(
    "/media/{category}/{fileName}",

    async Task<IResult> (
        string category,
        string fileName,
        HttpContext context,
        IHttpClientFactory factory) =>
    {
        var ticket = context.User
            .FindFirst("api_ticket")?.Value;

        if (string.IsNullOrWhiteSpace(ticket))
        {
            return Results.Unauthorized();
        }

        using var client =
            factory.CreateClient("PoshuBiniyogAPI");

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/Uploads/{Uri.EscapeDataString(category)}/{Uri.EscapeDataString(fileName)}"
        );

        request.Headers.TryAddWithoutValidation(
            "Cookie",
            "PoshuBiniyogAuth=" + ticket
        );

        using var response = await client.SendAsync(
            request,
            context.RequestAborted
        );

        if (!response.IsSuccessStatusCode)
        {
            return Results.StatusCode(
                (int)response.StatusCode
            );
        }

        var bytes =
            await response.Content.ReadAsByteArrayAsync(
                context.RequestAborted
            );

        var contentType =
            response.Content.Headers.ContentType?.MediaType
            ?? "application/octet-stream";

        context.Response.Headers["Cache-Control"] =
            "private, no-store";

        context.Response.Headers["X-Content-Type-Options"] =
            "nosniff";

        return Results.File(bytes, contentType);
    }

).RequireAuthorization();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();