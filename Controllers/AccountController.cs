
using FarmShare.DTOs;
using FarmShare.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace FarmShare.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAccountService accountService;
        private readonly IConfiguration configuration;

        public AccountController(
        IAccountService accountService,
        IConfiguration configuration)
        {
            this.accountService = accountService;
            this.configuration = configuration;
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginDto loginDto)
        {
            if (!ModelState.IsValid)
                return View(loginDto);

            string? token = await accountService.LoginAsync(loginDto);

            if (token == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid email or password.");

                return View(loginDto);
            }

            Response.Cookies.Append("FarmShareJwt", token,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = Request.IsHttps,
                    SameSite = SameSiteMode.Lax,
                    Path = "/",
                    Expires = DateTimeOffset.UtcNow.AddMinutes(
                    int.Parse(configuration["Jwt:ExpiryMinutes"]!))
                });

            // Read role from the generated JWT
            var jwtToken = new JwtSecurityTokenHandler().ReadJwtToken(token);

            string? role = jwtToken.Claims
                .FirstOrDefault(c =>
                    c.Type == "role" || c.Type == ClaimTypes.Role)?.Value;

            // Redirect according to user role
            return role switch
            {
                "Farmer" => RedirectToAction("Farmer", "DashboardTest"),
                "Provider" => RedirectToAction("Provider", "DashboardTest"),
                "Admin" => RedirectToAction("Admin", "DashboardTest"),
                _ => RedirectToAction(nameof(AccessDenied))
            };
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterDto registerDto)
        {
            if (!ModelState.IsValid)
                return View(registerDto);

            bool registered = await accountService.RegisterAsync(registerDto);

            if (!registered)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Registration failed. Email may already exist.");

                return View(registerDto);
            }

            TempData["Success"] = "Registration successful. Please login.";

            return RedirectToAction(nameof(Login));
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            Response.Cookies.Delete("FarmShareJwt",
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = Request.IsHttps,
                    SameSite = SameSiteMode.Lax,
                    Path = "/"
                });

            return RedirectToAction(nameof(Login));
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
