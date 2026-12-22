using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;

namespace PoshuBiniyog.Web.Services
{
    public static class AccountRoutes
    {
        private const string Scheme =
            CookieAuthenticationDefaults
                .AuthenticationScheme;

        private record Account(
            int Id,
            string FullName,
            string Email,
            string Role
        );

        public static void MapAccountRoutes(
            this WebApplication app)
        {
            // ==========================
            // LOGOUT
            // ==========================

            app.MapPost(
                "/account/logout",

                async (
                    HttpContext context,
                    [FromForm] string action) =>
                {
                    await context.SignOutAsync(
                        Scheme
                    );

                    return Results.LocalRedirect(
                        "/login"
                    );
                }
            );

            // ==========================
            // LOGIN
            // ==========================

            app.MapPost(
                "/account/login",

                async Task<IResult> (
                    HttpContext context,

                    IHttpClientFactory factory,

                    [FromForm] string email,

                    [FromForm] string password) =>
                {
                    var unavailable =
                        Results.LocalRedirect(
                            "/login?status=unavailable"
                        );

                    try
                    {
                        using var client =
                            factory.CreateClient(
                                "PoshuBiniyogAPI"
                            );

                        var loginData = new
                        {
                            email = email.Trim(),

                            passwordHash = password
                        };

                        using var response =
                            await client.PostAsJsonAsync(
                                "api/Auth/login",
                                loginData
                            );

                        if ((int)response.StatusCode
                            is 401 or 400)
                        {
                            return Results.LocalRedirect(
                                "/login?status=invalid"
                            );
                        }

                        if (!response.IsSuccessStatusCode)
                        {
                            return unavailable;
                        }

                        if (!response.Headers.TryGetValues(
                            "Set-Cookie",
                            out var values))
                        {
                            return unavailable;
                        }

                        var ticket =
                            SetCookieHeaderValue
                            .ParseList(values.ToList())
                            .FirstOrDefault(x =>
                                x.Name.Value ==
                                "PoshuBiniyogAuth"
                            );

                        var account =
                            await response.Content
                            .ReadFromJsonAsync<Account>();

                        if (account == null ||
                            ticket == null ||
                            !ticket.Value.HasValue)
                        {
                            return unavailable;
                        }

                        // Role Based Dashboard
                        var destination =
                            account.Role switch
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

                        var identity =
                            new ClaimsIdentity(
                                claims,
                                Scheme
                            );

                        var principal =
                            new ClaimsPrincipal(
                                identity
                            );

                        await context.SignInAsync(
                            Scheme,
                            principal
                        );

                        return Results.LocalRedirect(
                            destination
                        );
                    }
                    catch (Exception ex)
                        when (
                            ex is HttpRequestException
                            or TaskCanceledException
                            or JsonException)
                    {
                        app.Logger.LogWarning(
                            "Login API unavailable: {Type}",
                            ex.GetType().Name
                        );

                        return unavailable;
                    }
                }
            );
        }
    }
}