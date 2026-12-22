using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PoshuBiniyog.Model.Models;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace PoshuBiniyog.API.Data
{
    public static class FirstAdministrator
    {
        public static async Task CreateAsync(
            ApplicationDbContext db,
            IConfiguration configuration)
        {
            // Check existing administrator
            bool adminExists = await db.Users
                .AnyAsync(u =>
                    u.Role == "Administrator");

            if (adminExists)
            {
                return;
            }

            var email =
                configuration["BootstrapEmail"]?.Trim();

            var password =
                configuration["BootstrapPassword"];

            if (configuration.GetValue<bool>(
                "PromptForAdmin") &&
                !Console.IsInputRedirected)
            {
                Console.Write(
                    "Enter administrator email: ");

                email = Console.ReadLine()?.Trim();

                if (string.IsNullOrWhiteSpace(email))
                {
                    return;
                }

                Console.Write(
                    "Enter password (minimum 12 characters): ");

                var input = new StringBuilder();

                while (true)
                {
                    var key = Console.ReadKey(true);

                    if (key.Key == ConsoleKey.Enter)
                    {
                        break;
                    }

                    if (key.Key == ConsoleKey.Backspace &&
                        input.Length > 0)
                    {
                        input.Length--;
                    }
                    else if (!char.IsControl(key.KeyChar))
                    {
                        input.Append(key.KeyChar);
                    }
                }

                Console.WriteLine();

                password = input.ToString();
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                return;
            }

            if (!new EmailAddressAttribute()
                .IsValid(email))
            {
                Console.WriteLine(
                    "Invalid email address.");

                return;
            }

            if (email.Length > 150 ||
                string.IsNullOrWhiteSpace(password) ||
                password.Length < 12)
            {
                Console.WriteLine(
                    "Invalid email or password.");

                return;
            }

            email = email.ToLowerInvariant();

            if (await db.Users.AnyAsync(u =>
                u.Email.ToLower() == email))
            {
                Console.WriteLine(
                    "Email already exists.");

                return;
            }

            var admin = new User
            {
                FullName = "Administrator",

                Email = email,

                Role = "Administrator",

                IsActive = true,

                CreatedAt = DateTime.Now
            };

            var hasher = new PasswordHasher<User>();

            admin.PasswordHash =
                hasher.HashPassword(admin, password);

            db.Users.Add(admin);

            await db.SaveChangesAsync();

            Console.WriteLine(
                "Administrator created successfully.");
        }
    }
}