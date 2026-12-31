
using FarmShare.Data;
using FarmShare.Interfaces;
using FarmShare.Models;
using FarmShare.Repositories;
using FarmShare.Security;
using FarmShare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;

namespace FarmShare
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // MVC
            builder.Services.AddControllersWithViews(options =>
            {
                options.Filters.Add(
                    new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute()
                );
            });

            //marketplace (added by piyush)
            builder.Services.AddScoped<MarketplaceRepository>();

            builder.Services.AddScoped<IMarketplaceService,
                MarketplaceService>();

            // Database
            var connectionString =
                builder.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "DefaultConnection is not configured.");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseMySql(
                    connectionString,
                    ServerVersion.AutoDetect(connectionString)
                )
            );

            // Dependency Injection
            builder.Services.AddScoped<UserRepository>();
            builder.Services.AddScoped<IAccountService, AccountService>();
            builder.Services.AddScoped<JwtService>();

            builder.Services.AddScoped<ICloudinaryService, CloudinaryService>();

            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ICurrentUser, CurrentUser>();

            builder.Services.AddScoped<IPasswordHasher<User>,
                PasswordHasher<User>>();

            // JWT Configuration
            var jwtIssuer = builder.Configuration["Jwt:Issuer"]
                ?? throw new InvalidOperationException("JWT Issuer is missing.");

            var jwtAudience = builder.Configuration["Jwt:Audience"]
                ?? throw new InvalidOperationException("JWT Audience is missing.");

            var jwtKey = builder.Configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("JWT Key is missing.");

            var signingKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey));

            // Authentication
            builder.Services
                .AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme =
                        JwtBearerDefaults.AuthenticationScheme;

                    options.DefaultChallengeScheme =
                        JwtBearerDefaults.AuthenticationScheme;

                    options.DefaultForbidScheme =
                        JwtBearerDefaults.AuthenticationScheme;
                })
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters =
                        new TokenValidationParameters
                        {
                            ValidateIssuer = true,
                            ValidIssuer = jwtIssuer,

                            ValidateAudience = true,
                            ValidAudience = jwtAudience,

                            ValidateIssuerSigningKey = true,
                            IssuerSigningKey = signingKey,

                            ValidateLifetime = true,
                            ClockSkew = TimeSpan.FromMinutes(1),

                            NameClaimType = ClaimTypes.Name,
                            RoleClaimType = ClaimTypes.Role
                        };

                    options.Events = new JwtBearerEvents
                    {
                        // Read JWT from the login cookie
                        OnMessageReceived = context =>
                        {
                            context.Token =
                                context.Request.Cookies["FarmShareJwt"];

                            return Task.CompletedTask;
                        },

                        // Reject inactive users or changed roles
                        OnTokenValidated = async context =>
                        {
                            string? id = context.Principal?
                                .FindFirst(ClaimTypes.NameIdentifier)?.Value;

                            string? role = context.Principal?
                                .FindFirst(ClaimTypes.Role)?.Value;

                            if (!int.TryParse(id, out int userId))
                            {
                                context.Fail("Invalid user identity.");
                                return;
                            }

                            var db = context.HttpContext.RequestServices
                                .GetRequiredService<ApplicationDbContext>();

                            var user = await db.Users
                                .AsNoTracking()
                                .FirstOrDefaultAsync(u => u.Id == userId);

                            if (user == null ||
                                !user.IsActive ||
                                user.Role.ToString() != role)
                            {
                                context.Fail("User is inactive or invalid.");
                            }
                        },

                        // Redirect unauthenticated browser requests
                        OnChallenge = context =>
                        {
                            context.HandleResponse();
                            context.Response.Redirect("/Account/Login");

                            return Task.CompletedTask;
                        },

                        // Redirect users without permission
                        OnForbidden = context =>
                        {
                            context.Response.Redirect("/Account/AccessDenied");

                            return Task.CompletedTask;
                        }
                    };
                });

            // Authorization
            builder.Services.AddAuthorization();
            builder.Services.AddScoped<ReviewRepository>();
            builder.Services.AddScoped<IReviewService, ReviewService>();

            builder.Services.AddScoped<EquipmentRepository>();
            builder.Services.AddScoped<IEquipmentService, EquipmentService>();

            builder.Services.AddScoped<PaymentRepository>();
            builder.Services.AddScoped<IPaymentService, PaymentService>();

            builder.Services.AddHttpClient();

            var app = builder.Build();

            // Seed initial Admin account
            //await DbSeeder.SeedAdminAsync(app.Services);

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            // Authentication must run before Authorization
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}
