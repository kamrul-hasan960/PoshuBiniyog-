using Google.Apis.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoshuBiniyog.API.Data;
using PoshuBiniyog.Model.Models;
using System.Security.Claims;
using System.Security.Cryptography;

namespace PoshuBiniyog.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/Auth/google")]
public class GoogleAuthController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _configuration;

    public GoogleAuthController(
        ApplicationDbContext db,
        IConfiguration configuration)
    {
        _db = db;
        _configuration = configuration;
    }

    public record GoogleLoginRequest(string? IdToken);

    [HttpPost]
    public async Task<IActionResult> GoogleLogin(
        GoogleLoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IdToken))
        {
            return BadRequest("Google token is required.");
        }

        var clientId = _configuration[
            "Authentication:Google:ClientId"
        ];

        if (string.IsNullOrWhiteSpace(clientId))
        {
            return StatusCode(503,
                "Google authentication is not configured.");
        }

        GoogleJsonWebSignature.Payload payload;

        try
        {
            payload =
                await GoogleJsonWebSignature.ValidateAsync(
                    request.IdToken,
                    new GoogleJsonWebSignature.ValidationSettings
                    {
                        Audience = new[] { clientId }
                    });
        }
        catch (InvalidJwtException)
        {
            return Unauthorized("Invalid Google token.");
        }

        if (!payload.EmailVerified ||
            string.IsNullOrWhiteSpace(payload.Email) ||
            string.IsNullOrWhiteSpace(payload.Subject) ||
            payload.Subject.Length > 255)
        {
            return Unauthorized("Google identity is invalid.");
        }

        var email = payload.Email.Trim().ToLowerInvariant();

        if (email.Length > 150)
        {
            return BadRequest("Email is too long.");
        }

        var user = await _db.Users.FirstOrDefaultAsync(
            x => x.GoogleSubject == payload.Subject
        );

        if (user == null)
        {
            var existingEmail = await _db.Users.AnyAsync(
                x => x.Email.ToLower() == email
            );

            if (existingEmail)
            {
                return Conflict(
                    "An account already exists with this email. Please use your password."
                );
            }

            var name = string.IsNullOrWhiteSpace(payload.Name)
                ? email
                : payload.Name.Trim();

            if (name.Length > 100)
            {
                name = name[..100];
            }

            user = new User
            {
                FullName = name,
                Email = email,
                GoogleSubject = payload.Subject,
                Role = "Investor",
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            var randomPassword = Convert.ToHexString(
                RandomNumberGenerator.GetBytes(32)
            );

            user.PasswordHash =
                new PasswordHasher<User>().HashPassword(
                    user,
                    randomPassword
                );

            _db.Users.Add(user);

            await _db.SaveChangesAsync();
        }

        if (!user.IsActive)
        {
            return Unauthorized("Account is inactive.");
        }

        if (user.Role is not
            ("Investor" or "FarmOwner" or "Administrator"))
        {
            return Unauthorized("Invalid account role.");
        }

        var claims = new List<Claim>
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                user.Id.ToString()
            ),

            new Claim(
                ClaimTypes.Name,
                user.FullName
            ),

            new Claim(
                ClaimTypes.Email,
                user.Email
            ),

            new Claim(
                ClaimTypes.Role,
                user.Role
            )
        };

        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme
        );

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity)
        );

        return Ok(new
        {
            user.Id,
            user.FullName,
            user.Email,
            user.Role
        });
    }
}