
using FarmShare.Enums;
using FarmShare.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FarmShare.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAdminAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var configuration = scope.ServiceProvider
                .GetRequiredService<IConfiguration>();

            var passwordHasher = scope.ServiceProvider
                .GetRequiredService<IPasswordHasher<User>>();

            // Read Admin details from User Secrets
            string name = configuration["AdminSeed:Name"]
                ?? throw new InvalidOperationException("Admin name is missing.");

            string email = configuration["AdminSeed:Email"]
                ?? throw new InvalidOperationException("Admin email is missing.");

            string phone = configuration["AdminSeed:Phone"]
                ?? throw new InvalidOperationException("Admin phone is missing.");

            string password = configuration["AdminSeed:Password"]
                ?? throw new InvalidOperationException("Admin password is missing.");

            email = email.Trim().ToLowerInvariant();

            if (password.Length < 12)
                throw new InvalidOperationException(
                    "Admin password must contain at least 12 characters.");

            // Check whether this email already exists
            var existingUser = await context.Users
                .FirstOrDefaultAsync(u => u.Email == email);

            if (existingUser != null)
            {
                if (existingUser.Role != UserRole.Admin)
                {
                    throw new InvalidOperationException(
                        "Admin seed email already belongs to a non-admin user.");
                }

                Console.WriteLine("Admin account already exists.");
                return;
            }

            // Create Admin account
            var admin = new User
            {
                Name = name,
                Email = email,
                Phone = phone,
                Role = UserRole.Admin,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // Hash password before saving
            admin.PasswordHash = passwordHasher.HashPassword(
                admin, password);

            context.Users.Add(admin);

            await context.SaveChangesAsync();

            Console.WriteLine("Admin account created successfully.");
        }
    }
}
