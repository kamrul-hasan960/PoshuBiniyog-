using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;

namespace PoshuBiniyog.Web.Services
{
    public static class GoogleAccountRoutes
    {
        private const string GoogleScheme = "Google";

        private const string ExternalScheme = "GoogleExternal";

        private const string MainScheme =
            CookieAuthenticationDefaults.AuthenticationScheme;

        private record Account(
            int Id,
            string FullName,
            string Email,
            string Role
        );

        public static IServiceCollection AddGoogleLogin(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var clientId =
                configuration["Authentication:Google:ClientId"];

            var clientSecret =
                configuration["Authentication:Google:ClientSecret"];

            if (string.IsNullOrWhiteSpace(clientId) ||
                string.IsNullOrWhiteSpace(clientSecret))
            {
                Console.WriteLine(
                    "GOOGLE AUTH: Configuration missing."
                );

                return services;
            }

            services.AddAuthentication()

                .AddCookie(ExternalScheme, options =>
                {
                    options.Cookie.Name =
                        "PoshuBiniyogGoogleExternal";

                    options.Cookie.HttpOnly = true;

                    options.Cookie.SecurePolicy =
                        CookieSecurePolicy.Always;

                    options.Cookie.SameSite =
                        Microsoft.AspNetCore.Http.SameSiteMode.Lax;

                    options.ExpireTimeSpan =
                        TimeSpan.FromMinutes(5);

                    options.SlidingExpiration = false;
                })

                .AddOpenIdConnect(GoogleScheme, options =>
                {
                    options.Authority =
                        "https://accounts.google.com";

                    options.ClientId = clientId;

                    options.ClientSecret = clientSecret;

                    options.SignInScheme = ExternalScheme;

                    options.CallbackPath = "/signin-google";

                    options.ResponseType = "code";

                    options.ResponseMode = "query";

                    options.UsePkce = true;

                    options.RequireHttpsMetadata = true;

                    options.SaveTokens = true;

                    options.MapInboundClaims = false;

                    options.Scope.Clear();

                    options.Scope.Add("openid");

                    options.Scope.Add("profile");

                    options.Scope.Add("email");

                    // Google Authentication Error
                    options.Events.OnRemoteFailure = context =>
                    {
                        Console.WriteLine(
                            "GOOGLE AUTH ERROR: " +
                            context.Failure?.Message
                        );

                        context.HandleResponse();

                        context.Response.Redirect(
                            "/login?status=google_failed"
                        );

                        return Task.CompletedTask;
                    };
                });

            return services;
        }

        public static void MapGoogleAccountRoutes(
            this WebApplication app)
        {
            var clientId =
                app.Configuration["Authentication:Google:ClientId"];

            var clientSecret =
                app.Configuration["Authentication:Google:ClientSecret"];

            var googleEnabled =
                !string.IsNullOrWhiteSpace(clientId) &&
                !string.IsNullOrWhiteSpace(clientSecret);

            // Start Google Login
            app.MapPost(
                "/account/google",

                async Task<IResult> (
                    HttpContext context,
                    [FromForm] string action) =>
                {
                    if (!googleEnabled)
                    {
                        Console.WriteLine(
                            "GOOGLE AUTH: Google login is not configured."
                        );

                        return Results.LocalRedirect(
                            "/login?status=google_unavailable"
                        );
                    }

                    if (!context.Request.IsHttps)
                    {
                        Console.WriteLine(
                            "GOOGLE AUTH: HTTPS is required."
                        );

                        return Results.LocalRedirect(
                            "/login?status=google_unavailable"
                        );
                    }

                    if (action != "google")
                    {
                        return Results.LocalRedirect("/login");
                    }

                    await context.SignOutAsync(
                        ExternalScheme
                    );

                    var properties = new AuthenticationProperties
                    {
                        RedirectUri = "/account/google/complete"
                    };

                    Console.WriteLine(
                        "GOOGLE AUTH: Redirecting to Google."
                    );

                    return Results.Challenge(
                        properties,

                        new[] { GoogleScheme }
                    );
                }

            ).AllowAnonymous();

            // Complete Google Login
            app.MapGet(
                "/account/google/complete",

                async Task<IResult> (
                    HttpContext context,
                    IHttpClientFactory factory) =>
                {
                    if (!googleEnabled)
                    {
                        return Results.LocalRedirect(
                            "/login?status=google_unavailable"
                        );
                    }

                    try
                    {
                        Console.WriteLine(
                            "GOOGLE AUTH: Callback received."
                        );

                        var external =
                            await context.AuthenticateAsync(
                                ExternalScheme
                            );

                        var idToken =
                            external.Properties?
                                .GetTokenValue("id_token");

                        await context.SignOutAsync(
                            ExternalScheme
                        );

                        if (!external.Succeeded)
                        {
                            Console.WriteLine(
                                "GOOGLE AUTH ERROR: External authentication failed."
                            );

                            return Results.LocalRedirect(
                                "/login?status=google_failed"
                            );
                        }

                        if (string.IsNullOrWhiteSpace(idToken))
                        {
                            Console.WriteLine(
                                "GOOGLE AUTH ERROR: ID token not found."
                            );

                            return Results.LocalRedirect(
                                "/login?status=google_failed"
                            );
                        }

                        Console.WriteLine(
                            "GOOGLE AUTH: ID token received."
                        );

                        using var client =
                            factory.CreateClient(
                                "PoshuBiniyogAPI"
                            );

                        using var response =
                            await client.PostAsJsonAsync(
                                "api/Auth/google",

                                new
                                {
                                    idToken
                                },

                                context.RequestAborted
                            );

                        Console.WriteLine(
                            "GOOGLE API STATUS: " +
                            (int)response.StatusCode
                        );

                        if (response.StatusCode ==
                            HttpStatusCode.Conflict)
                        {
                            Console.WriteLine(
                                "GOOGLE AUTH ERROR: Account already exists."
                            );

                            return Results.LocalRedirect(
                                "/login?status=google_exists"
                            );
                        }

                        if (response.StatusCode ==
                            HttpStatusCode.Unauthorized)
                        {
                            Console.WriteLine(
                                "GOOGLE AUTH ERROR: API rejected authentication."
                            );

                            return Results.LocalRedirect(
                                "/login?status=google_failed"
                            );
                        }

                        if (!response.IsSuccessStatusCode)
                        {
                            Console.WriteLine(
                                "GOOGLE AUTH ERROR: API request failed."
                            );

                            return Results.LocalRedirect(
                                "/login?status=google_unavailable"
                            );
                        }

                        if (!response.Headers.TryGetValues(
                            "Set-Cookie",

                            out var cookies))
                        {
                            Console.WriteLine(
                                "GOOGLE AUTH ERROR: API cookie missing."
                            );

                            return Results.LocalRedirect(
                                "/login?status=google_unavailable"
                            );
                        }

                        var ticket = SetCookieHeaderValue
                            .ParseList(cookies.ToList())

                            .FirstOrDefault(x =>
                                x.Name.Value == "PoshuBiniyogAuth"
                            );

                        var account = await response.Content
                            .ReadFromJsonAsync<Account>(
                                cancellationToken:
                                    context.RequestAborted
                            );

                        if (account == null ||
                            ticket == null ||
                            !ticket.Value.HasValue)
                        {
                            Console.WriteLine(
                                "GOOGLE AUTH ERROR: Invalid API account or ticket."
                            );

                            return Results.LocalRedirect(
                                "/login?status=google_unavailable"
                            );
                        }

                        // Role Based Dashboard
                        var destination = account.Role switch
                        {
                            "Administrator" =>
                                "/admin-dashboard",

                            "Investor" =>
                                "/investor-dashboard",

                            "FarmOwner" =>
                                "/farmer-dashboard",

                            _ => null
                        };

                        if (destination == null)
                        {
                            return Results.LocalRedirect(
                                "/access-denied"
                            );
                        }

                        // User Claims
                        var claims = new[]
                        {
                            new Claim(
                                ClaimTypes.NameIdentifier,

                                account.Id.ToString()
                            ),

                            new Claim(
                                ClaimTypes.Name,

                                account.FullName
                            ),

                            new Claim(
                                ClaimTypes.Email,

                                account.Email
                            ),

                            new Claim(
                                ClaimTypes.Role,

                                account.Role
                            ),

                            new Claim(
                                "api_ticket",

                                ticket.Value.ToString()
                            )
                        };

                        var identity = new ClaimsIdentity(
                            claims,

                            MainScheme
                        );

                        var principal =
                            new ClaimsPrincipal(identity);

                        await context.SignInAsync(
                            MainScheme,

                            principal
                        );

                        Console.WriteLine(
                            "GOOGLE AUTH: Login successful."
                        );

                        return Results.LocalRedirect(
                            destination
                        );
                    }

                    catch (Exception ex) when (
                        ex is HttpRequestException
                        or TaskCanceledException
                        or JsonException
                        or FormatException)
                    {
                        Console.WriteLine(
                            "GOOGLE AUTH ERROR TYPE: " +
                            ex.GetType().Name
                        );

                        return Results.LocalRedirect(
                            "/login?status=google_unavailable"
                        );
                    }
                }

            ).AllowAnonymous();
        }
    }
}