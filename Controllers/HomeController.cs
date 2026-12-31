using FarmShare.Interfaces;
using FarmShare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace FarmShare.Controllers
{
    public class HomeController : Controller
    {
        private readonly IMarketplaceService
            _marketplaceService;

        public HomeController(
            IMarketplaceService marketplaceService)
        {
            _marketplaceService = marketplaceService;
        }

        [AllowAnonymous]
        [HttpGet("/")]
        public async Task<IActionResult> Index()
        {
            var equipment = await _marketplaceService
                .GetLatestEquipmentAsync();

            return View(equipment);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id
                    ?? HttpContext.TraceIdentifier
            });
        }
    }
}