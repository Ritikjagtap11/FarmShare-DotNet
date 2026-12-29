using FarmShare.Data;
using FarmShare.Models;
using Microsoft.EntityFrameworkCore;

namespace FarmShare.Repositories
{
    public class UserRepository
    {
        private readonly ApplicationDbContext context;

        public UserRepository(ApplicationDbContext context)
        {
            this.context = context;
        }

        // Find user using email
        public async Task<User?> GetByEmailAsync(string email)
        {
            string normalizedEmail = email.Trim().ToLowerInvariant();

            return await context.Users
                .FirstOrDefaultAsync(u => u.Email == normalizedEmail);
        }

        // Check whether email already exists
        public async Task<bool> EmailExistsAsync(string email)
        {
            string normalizedEmail = email.Trim().ToLowerInvariant();

            return await context.Users
                .AnyAsync(u => u.Email == normalizedEmail);
        }

        // Add new user to database
        public async Task AddAsync(User user)
        {
            await context.Users.AddAsync(user);
            await context.SaveChangesAsync();
        }
    }
}
