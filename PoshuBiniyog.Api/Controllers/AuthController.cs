using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoshuBiniyog.API.Data;
using PoshuBiniyog.Model.Models;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace PoshuBiniyog.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        private readonly PasswordHasher<User> _hasher
            = new();

        public AuthController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // Registration Model
        public record Registration(

            [Required, MaxLength(100)]
            string FullName,

            [Required, EmailAddress, MaxLength(150)]
            string Email,

            [Required, MinLength(8), MaxLength(128)]
            string PasswordHash,

            [MaxLength(20)]
            string? Phone,

            [MaxLength(250)]
            string? Address
        );

        // Login Model
        public record Credentials(
            string? Email,
            string? PasswordHash
        );

        // ==========================
        // REGISTER
        // ==========================

        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register(
            Registration input)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var email = input.Email
                .Trim()
                .ToLowerInvariant();

            var existingUser = await _context.Users
                .AnyAsync(u =>
                    u.Email.ToLower() == email);

            if (existingUser)
            {
                return BadRequest(
                    "Email already exists.");
            }

            if (string.IsNullOrWhiteSpace(
                input.PasswordHash))
            {
                return BadRequest(
                    "Password is required.");
            }

            var user = new User
            {
                FullName = input.FullName.Trim(),

                Email = email,

                Phone = input.Phone,

                Address = input.Address,

                Role = "Investor",

                IsActive = true,

                CreatedAt = DateTime.Now
            };

            user.PasswordHash =
                _hasher.HashPassword(
                    user,
                    input.PasswordHash
                );

            _context.Users.Add(user);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Registration successful.",
                user.Id,
                user.FullName,
                user.Email,
                user.Role
            });
        }

        // ==========================
        // LOGIN
        // ==========================

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login(
            [FromBody] Credentials input)
        {
            var email = input.Email?
                .Trim()
                .ToLowerInvariant() ?? "";

            var password = input.PasswordHash ?? "";

            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                return BadRequest(
                    "Email and password are required.");
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.Email.ToLower() == email);

            if (user == null || !user.IsActive)
            {
                return Unauthorized(
                    "Invalid email or password.");
            }

            PasswordVerificationResult result;

            try
            {
                result = _hasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    password
                );
            }
            catch (FormatException)
            {
                return Unauthorized(
                    "Invalid email or password.");
            }

            if (result ==
                PasswordVerificationResult.Failed)
            {
                return Unauthorized(
                    "Invalid email or password.");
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
                CookieAuthenticationDefaults
                    .AuthenticationScheme
            );

            var principal =
                new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults
                    .AuthenticationScheme,
                principal
            );

            return Ok(new
            {
                Message = "Login successful.",
                user.Id,
                user.FullName,
                user.Email,
                user.Role
            });
        }

        // ==========================
        // LOGOUT
        // ==========================

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults
                    .AuthenticationScheme
            );

            return Ok("Logout successful.");
        }

        // ==========================
        // CURRENT USER
        // ==========================

        [HttpGet("me")]
        public IActionResult GetCurrentUser()
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return Unauthorized();
            }

            return Ok(new
            {
                Id = User.FindFirstValue(
                    ClaimTypes.NameIdentifier),

                FullName = User.Identity.Name,

                Email = User.FindFirstValue(
                    ClaimTypes.Email),

                Role = User.FindFirstValue(
                    ClaimTypes.Role)
            });
        }
    }
}