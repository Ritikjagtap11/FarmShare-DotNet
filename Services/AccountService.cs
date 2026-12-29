using FarmShare.DTOs;
using FarmShare.Enums;
using FarmShare.Interfaces;
using FarmShare.Models;
using FarmShare.Repositories;
using FarmShare.Security;
using Microsoft.AspNetCore.Identity;

namespace FarmShare.Services
{
    public class AccountService : IAccountService
    {
        private readonly UserRepository userRepository;
        private readonly JwtService jwtService;
        private readonly IPasswordHasher<User> passwordHasher;

        public AccountService(
            UserRepository userRepository,
            JwtService jwtService,
            IPasswordHasher<User> passwordHasher)
        {
            this.userRepository = userRepository;
            this.jwtService = jwtService;
            this.passwordHasher = passwordHasher;
        }

        // User Registration
        public async Task<bool> RegisterAsync(RegisterDto registerDto)
        {
            string email = registerDto.Email.Trim().ToLowerInvariant();

            // Only Farmer and Provider can register
            if (registerDto.Role != UserRole.Farmer &&
                registerDto.Role != UserRole.Provider)
            {
                return false;
            }

            // Check duplicate email
            if (await userRepository.EmailExistsAsync(email))
            {
                return false;
            }

            var user = new User
            {
                Name = registerDto.Name.Trim(),
                Email = email,
                Phone = registerDto.Phone.Trim(),
                Role = registerDto.Role.Value,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // Hash password before saving
            user.PasswordHash = passwordHasher.HashPassword(
                user,
                registerDto.Password);

            await userRepository.AddAsync(user);

            return true;
        }

        // User Login
        public async Task<string?> LoginAsync(LoginDto loginDto)
        {
            string email = loginDto.Email.Trim().ToLowerInvariant();

            var user = await userRepository.GetByEmailAsync(email);

            // User not found or inactive
            if (user == null || !user.IsActive)
            {
                return null;
            }

            // Verify password
            var result = passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                loginDto.Password);

            if (result == PasswordVerificationResult.Failed)
            {
                return null;
            }

            // Generate JWT token
            return jwtService.GenerateToken(user);
        }
    }
}