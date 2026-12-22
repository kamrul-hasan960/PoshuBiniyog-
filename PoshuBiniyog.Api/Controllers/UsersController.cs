using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoshuBiniyog.API.Data;
using PoshuBiniyog.Model.Models;
using System.ComponentModel.DataAnnotations;

namespace PoshuBiniyog.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Administrator")]
    public class UsersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        private readonly PasswordHasher<User> _hasher
            = new();

        public UsersController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public record UpdateProfile(

            [Required, MaxLength(100)]
            string FullName,

            [Required, EmailAddress, MaxLength(150)]
            string Email,

            [MaxLength(20)]
            string? Phone,

            [MaxLength(250)]
            string? Address,

            [Required]
            string Role
        );

        // Get All Users
        [HttpGet]
        public async Task<IActionResult> GetUsers()
        {
            var users = await _context.Users
                .AsNoTracking()
                .OrderByDescending(u => u.Id)
                .Select(u => new
                {
                    u.Id,
                    u.FullName,
                    u.Email,
                    u.Role,
                    u.Phone,
                    u.Address,
                    u.IsActive,
                    u.CreatedAt
                })
                .ToListAsync();

            return Ok(users);
        }

        // Get Single User
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetUser(int id)
        {
            var user = await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == id)
                .Select(u => new
                {
                    u.Id,
                    u.FullName,
                    u.Email,
                    u.Role,
                    u.Phone,
                    u.Address,
                    u.IsActive,
                    u.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (user == null)
            {
                return NotFound("User not found.");
            }

            return Ok(user);
        }

        // Create User
        [HttpPost]
        public async Task<IActionResult> AddUser(
            User user)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            user.Email = user.Email
                .Trim()
                .ToLowerInvariant();

            if (await _context.Users.AnyAsync(u =>
                u.Email.ToLower() == user.Email))
            {
                return BadRequest(
                    "Email already exists.");
            }

            string[] roles =
            {
                "Investor",
                "FarmOwner",
                "Administrator"
            };

            if (!roles.Contains(user.Role))
            {
                return BadRequest("Invalid role.");
            }

            if (string.IsNullOrWhiteSpace(
                user.PasswordHash) ||
                user.PasswordHash.Length < 8)
            {
                return BadRequest(
                    "Password must contain at least 8 characters.");
            }

            user.Id = 0;

            user.FullName = user.FullName.Trim();

            user.IsActive = true;

            user.CreatedAt = DateTime.Now;

            user.PasswordHash =
                _hasher.HashPassword(
                    user,
                    user.PasswordHash
                );

            _context.Users.Add(user);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                user.Id,
                user.FullName,
                user.Email,
                user.Role
            });
        }

        // Update User
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateUser(
            int id,
            UpdateProfile updated)
        {
            var user = await _context.Users
                .FindAsync(id);

            if (user == null)
            {
                return NotFound("User not found.");
            }

            var email = updated.Email
                .Trim()
                .ToLowerInvariant();

            if (await _context.Users.AnyAsync(u =>
                u.Email.ToLower() == email &&
                u.Id != id))
            {
                return BadRequest(
                    "Email already exists.");
            }

            if (updated.Role is not
                ("Investor" or
                 "FarmOwner" or
                 "Administrator"))
            {
                return BadRequest("Invalid role.");
            }

            if (id == _context.ViewerId &&
                user.Role != updated.Role)
            {
                return BadRequest(
                    "You cannot change your own role.");
            }

            user.FullName = updated.FullName.Trim();

            user.Email = email;

            user.Phone = updated.Phone;

            user.Address = updated.Address;

            user.Role = updated.Role;

            await _context.SaveChangesAsync();

            return Ok("User updated successfully.");
        }

        // Deactivate User
        [HttpPut("{id:int}/deactivate")]
        public async Task<IActionResult> DeactivateUser(
            int id)
        {
            var user = await _context.Users
                .FindAsync(id);

            if (user == null)
            {
                return NotFound("User not found.");
            }

            if (id == _context.ViewerId)
            {
                return BadRequest(
                    "You cannot deactivate yourself.");
            }

            user.IsActive = false;

            await _context.SaveChangesAsync();

            return Ok("User deactivated successfully.");
        }
    }
}